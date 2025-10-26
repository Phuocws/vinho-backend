using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;
using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Domain.Entities;
using vinho_backend.Domain.Enums;
using vinho_backend.Persistence.DBContext;

namespace vinho_backend.Infrastructure.Services.RAGs
{
	/// <summary>
	/// Retrieval-Augmented Generation (RAG) chat service.
	/// </summary>
	public class RagChatService : IRagChatService
	{
		private readonly IEmbeddingService _embeddingService;
		private readonly IVectorSearchService _vectorSearchService;
		private readonly IAIService _aiService;
		private readonly ViNhoDBContext _dbContext;
		private readonly ILogger<RagChatService> _logger;
		private readonly IValidator<RagQueryRequest> _requestValidator;

		public RagChatService(IEmbeddingService embeddingService, IVectorSearchService vectorSearchService, IAIService aiService, ViNhoDBContext dbContext, ILogger<RagChatService> logger, IValidator<RagQueryRequest> requestValidator)
		{
			_embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
			_vectorSearchService = vectorSearchService ?? throw new ArgumentNullException(nameof(vectorSearchService));
			_aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
			_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
			_requestValidator = requestValidator;
		}

		public async Task<BaseResponse<string>> GenerateResponseAsync(RagQueryRequest request, CancellationToken cancellationToken)
		{
			var validationResult = await _requestValidator.ValidateAsync(request, cancellationToken);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				_logger.LogWarning("RagChatService: Validation failed for user {UserId}. Errors: {Errors}", request.UserId, string.Join("; ", errors));
				return BaseResponse<string>.Fail("Validation failed: " + string.Join("; ", errors), errors);
			}

			_logger.LogInformation("RagChatService: GenerateResponseAsync called for user {UserId}. Question: {Question}", request.UserId, request.Question);

			try
			{
				// 1. Create embedding for the question
				_logger.LogDebug("Generating embedding for user question...");
				var queryEmbeddingResponse = await _embeddingService.GetEmbeddingAsync(request.Question, cancellationToken);
				if (queryEmbeddingResponse.Payload == null || queryEmbeddingResponse.Payload.Count == 0)
				{
					_logger.LogWarning("Embedding generation returned null/empty for user {UserId}", request.UserId);
					return BaseResponse<string>.Fail("Failed to generate embedding for the provided question.");
				}

				// 2. Vector search to find relevant transactions
				_logger.LogDebug("Searching vector index for nearest neighbors...");
				var searchResultsResponse = await _vectorSearchService.SearchByEmbeddingAsync(request.UserId, queryEmbeddingResponse.Payload, topK: 20, cancellationToken);
				if (searchResultsResponse == null || !searchResultsResponse.IsSuccess)
				{
					_logger.LogWarning("Vector search returned null or failed for user {UserId}", request.UserId);
					return BaseResponse<string>.Fail("Vector search failed.");
				}

				var resultList = searchResultsResponse.Payload?.ToList() ?? [];
				if (resultList.Count == 0)
				{
					_logger.LogInformation("No vector search matches for user {UserId}", request.UserId);

					// Even when no context is found, still call the AI with empty context but instruct to say there is no related transaction
					var noContextPrompt = BuildPrompt(string.Empty, request.Question);
					var fallbackResponse = await _aiService.GenerateChatResponseAsync(noContextPrompt, cancellationToken);

					if (!fallbackResponse.IsSuccess)
						return BaseResponse<string>.Fail("AI fallback generation failed.");

					return BaseResponse<string>.Success(fallbackResponse.Payload ?? string.Empty);
				}

				// 3. Extract transaction IDs from search results
				var ids = resultList.Select(r => r.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
				if (ids.Count == 0)
				{
					_logger.LogWarning("Vector search returned results but no valid IDs.");
					var noIdPrompt = BuildPrompt(string.Empty, request.Question);

					var respNoId = await _aiService.GenerateChatResponseAsync(noIdPrompt, cancellationToken);
					if (!respNoId.IsSuccess)
						return BaseResponse<string>.Fail("AI generation failed for no-id fallback.");

					return BaseResponse<string>.Success(respNoId.Payload ?? string.Empty);
				}

				// 4. Query DB for Transactions (including Category). Replace `Transactions`/`Category` if your model differs.
				_logger.LogDebug("Querying database for {Count} transactions...", ids.Count);
				List<Transaction> transactions;
				try
				{
					transactions = await _dbContext.Transactions
						.Include(t => t.Category)
						.Where(t => ids.Contains(t.Id.ToString()))
						.OrderByDescending(t => t.TransactionDate)
						.ToListAsync(cancellationToken);
				}
				catch (Exception dbEx)
				{
					_logger.LogError(dbEx, "Database query for transactions failed");
					return BaseResponse<string>.Fail("Database query for transactions failed.");
				}

				if (transactions == null || transactions.Count == 0)
				{
					_logger.LogInformation("No transactions found in DB for provided ids.");
					var emptyContextPrompt = BuildPrompt(string.Empty, request.Question);
					var resp = await _aiService.GenerateChatResponseAsync(emptyContextPrompt, cancellationToken);

					if (!resp.IsSuccess)
						return BaseResponse<string>.Fail("AI generation failed for empty-context fallback.");

					return BaseResponse<string>.Success(resp.Payload ?? string.Empty);
				}

				// 5. Format the context text
				var contextText = FormatTransactionsContext(transactions);

				// 6. Build final prompt and call AI service
				var finalPrompt = BuildPrompt(contextText, request.Question);

				_logger.LogDebug("Calling AI service with assembled prompt...");
				BaseResponse<string> aiResponse;
				try
				{
					aiResponse = await _aiService.GenerateChatResponseAsync(finalPrompt, cancellationToken)
						.ConfigureAwait(false);
				}
				catch (Exception aiEx)
				{
					_logger.LogError(aiEx, "AI service call failed");
					return BaseResponse<string>.Fail("AI service call failed.");
				}

				if (!aiResponse.IsSuccess)
				{
					_logger.LogError("AI service returned failure: {Message}", aiResponse.Message);
					return BaseResponse<string>.Fail("AI service returned failure: " + aiResponse.Message);
				}

				_logger.LogInformation("RagChatService generated response for user {UserId}", request.UserId);
				_logger.LogDebug("AI Response: {Response}", aiResponse.Payload);

				return BaseResponse<string>.Success(aiResponse.Payload ?? string.Empty);
			}
			catch (OperationCanceledException)
			{
				_logger.LogInformation("GenerateResponseAsync cancelled for user {UserId}", request.UserId);
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error in RagChatService.GenerateResponseAsync");
				return BaseResponse<string>.Fail("Unexpected error occurred. Please try again later.");
			}
		}

		private static string FormatTransactionsContext(IEnumerable<Transaction> transactions)
		{
			var sb = new StringBuilder();
			// Use InvariantCulture for consistent internal formatting if needed,
			// but vi-VN is good for the final Vietnamese formatting helper.
			var culture = new System.Globalization.CultureInfo("vi-VN");
			sb.AppendLine("Relevant transactions:"); // Switched to English label for consistency

			foreach (var t in transactions)
			{
				var date = t.TransactionDate.ToString("yyyy-MM-dd");
				var category = t.Category?.Name ?? "Uncategorized"; // English label
				var description = string.IsNullOrWhiteSpace(t.Description) ? "-" : t.Description;

				var absoluteAmount = Math.Abs(t.Amount);
				var formattedAmount = absoluteAmount.ToString("N0", culture);
				var finalAmountString = "";

				// Determine sign based on Category Type
				if (t.Category != null) // Check if Category object is loaded
				{
					if (t.Category.Type == CategoryType.Expense)
					{
						finalAmountString = $"-{formattedAmount} đ";
					}
					else if (t.Category.Type == CategoryType.Income)
					{
						finalAmountString = $"+{formattedAmount} đ";
					}
				}
				else // Fallback if Category object isn't loaded (less ideal)
				{
					if (t.Amount < 0)
					{
						finalAmountString = $"-{formattedAmount} đ";
					}
					else if (t.Amount > 0)
					{
						finalAmountString = $"+{formattedAmount} đ";
					}
					else
					{
						finalAmountString = $"0 đ";
					}
				}

				// Removed Transaction ID
				sb.AppendLine($"- {date}, {category}, {description}, {finalAmountString}");
			}
			return sb.ToString();
		}

		private static string BuildPrompt(string contextText, string userQuestion)
		{
			var sb = new StringBuilder();
			// Role Setting (Persona)
			sb.AppendLine("You are a helpful and concise assistant for the 'Ví Nhỏ' personal finance application.");

			// Core Instruction: Use Context
			sb.AppendLine("Strictly use ONLY the information provided in the 'CONTEXT' section below to answer the user's question.");
			sb.AppendLine("If the context does not contain the necessary information to answer the question accurately, clearly state that you don't have enough information from the provided transactions.");

			// Formatting Rule: Currency placement & normalization with regex & value thresholds
			sb.AppendLine();
			sb.AppendLine("VIETNAMESE CURRENCY FORMAT RULE:");
			sb.AppendLine("-- When displaying or referring to amounts of money, always write the currency unit *after* the number, not before it.");
			sb.AppendLine("-- Examples: '1.5 triệu', '250K', '900đ', '3.2 tỉ'.");
			sb.AppendLine("-- Never write like 'đ900' or 'K250'.");
			sb.AppendLine("-- Always normalize and scale money amounts as follows:");
			sb.AppendLine("     • If amount >= 1,000,000,000 → use 'tỉ' (divide by 1,000,000,000).");
			sb.AppendLine("     • If amount >= 1,000,000 → use 'triệu' (divide by 1,000,000).");
			sb.AppendLine("     • If amount >= 1,000 → use 'K' (divide by 1,000).");
			sb.AppendLine("     • If amount < 1,000 → use 'đ'.");
			sb.AppendLine("-- Always keep up to 2 decimal places if necessary (e.g. '1.25 triệu', '2.4 tỉ').");
			sb.AppendLine("-- Regex enforcement:");
			sb.AppendLine("     - All valid formatted money strings must match this pattern:");
			sb.AppendLine("       (?<=\\d)(\\.?\\d{0,2})?(\\s?(đ|K|triệu|tỉ))\\b");
			sb.AppendLine("-- Normalize all currency expressions to this style when answering, regardless of user input format.");

			// Context Section
			sb.AppendLine(); // Add spacing
			sb.AppendLine("CONTEXT:");
			if (string.IsNullOrWhiteSpace(contextText) || contextText == "Relevant transactions:") // Check if context is effectively empty
				sb.AppendLine("(No relevant transactions found in the provided context)");
			else
				sb.AppendLine(contextText.Trim()); // Trim() context just in case

			// User Question Section
			sb.AppendLine();
			sb.AppendLine("USER QUESTION:");
			sb.AppendLine(userQuestion);

			// Final Output Instruction
			sb.AppendLine();
			sb.AppendLine("RESPONSE INSTRUCTION:");
			sb.AppendLine("-- Answer CLEARLY and CONCISELY based *only* on the provided CONTEXT.");
			sb.AppendLine("-- Respond **ONLY IN VIETNAMESE** (Tiếng Việt).");
			sb.AppendLine("-- Do NOT add any greetings, summaries, or self-introductions.");
			sb.AppendLine("-- Output the answer directly.");
			sb.AppendLine("-- Apply the CURRENCY FORMAT RULE consistently in all monetary values within the response.");

			return sb.ToString();
		}
	}
}