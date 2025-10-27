using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;
using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.DTOs.Requests.Conversations;
using vinho_backend.Application.DTOs.Requests.Messages;
using vinho_backend.Application.DTOs.Responses.AIs;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.Interfaces.Services;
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
		private readonly IMessageService _messageService;
		private readonly IConversationService _conversationService;
		private readonly IAIService _aiService;
		private readonly ViNhoDBContext _dbContext;
		private readonly ILogger<RagChatService> _logger;
		private readonly IValidator<RagQueryRequest> _requestValidator;

		public RagChatService(IEmbeddingService embeddingService, IVectorSearchService vectorSearchService, IAIService aiService, ViNhoDBContext dbContext, ILogger<RagChatService> logger, IValidator<RagQueryRequest> requestValidator, IMessageService messageService, IConversationService conversationService)
		{
			_embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
			_vectorSearchService = vectorSearchService ?? throw new ArgumentNullException(nameof(vectorSearchService));
			_aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
			_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
			_requestValidator = requestValidator;
			_messageService = messageService;
			_conversationService = conversationService;
		}

		public async Task<BaseResponse<RagQueryRespone>> GenerateResponseAsync(RagQueryRequest request, CancellationToken cancellationToken)
		{
			var validationResult = await _requestValidator.ValidateAsync(request, cancellationToken);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				_logger.LogWarning("RagChatService: Validation failed for user {UserId}. Errors: {Errors}", request.UserId, string.Join("; ", errors));
				return BaseResponse<RagQueryRespone>.Fail("Validation failed: " + string.Join("; ", errors), errors);
			}

			_logger.LogInformation("RagChatService: GenerateResponseAsync called for user {UserId}. Question: {Question}", request.UserId, request.Question);

			// Ensure conversation exists
			if (request.ConversationId == null || request.ConversationId == Guid.Empty)
			{
				_logger.LogDebug("No ConversationId provided. Creating new conversation for user {UserId}", request.UserId);
				try
				{
					var createConvReq = new CreateConversationRequest
					{
						UserId = request.UserId,
						Title = "[" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + "] " + request.Question.Trim().Substring(0, Math.Min(20, request.Question.Length)) + "..."
					};
					var created = await _conversationService.CreateConversationAsync(createConvReq).ConfigureAwait(false);
					if (created == Guid.Empty)
					{
						_logger.LogError("Failed to create new conversation for user {UserId}", request.UserId);
						return BaseResponse<RagQueryRespone>.Fail("Failed to create conversation.");
					}
					request.ConversationId = created;
					_logger.LogDebug("Created new conversation {ConversationId} for user {UserId}", request.ConversationId, request.UserId);
				}
				catch (Exception convEx)
				{
					_logger.LogError(convEx, "Exception occurred while creating conversation for user {UserId}", request.UserId);
					return BaseResponse<RagQueryRespone>.Fail("Failed to create conversation due to an internal error.");
				}
			}

			try
			{
				// 1. Create message in conversation for user question
				try
				{
					var createMsgReq = new CreateMessageRequest
					{
						ConversationId = request.ConversationId ?? Guid.Empty,
						Sender = SenderType.User,
						Content = request.Question
					};
					var created = await _messageService.CreateMessageAsync(createMsgReq).ConfigureAwait(false);
					if (!created)
					{
						_logger.LogWarning("Failed to persist user message for conversation {ConversationId}", request.ConversationId);
					}
				}
				catch (Exception persistEx)
				{
					_logger.LogWarning(persistEx, "Failed to persist user message or create conversation (non-fatal)");
				}

				// 2. Create embedding for the question
				_logger.LogDebug("Generating embedding for user question...");
				var queryEmbeddingResponse = await _embeddingService.GetEmbeddingAsync(request.Question, cancellationToken);
				if (queryEmbeddingResponse.Payload == null || queryEmbeddingResponse.Payload.Count == 0)
				{
					_logger.LogWarning("Embedding generation returned null/empty for user {UserId}", request.UserId);
					return BaseResponse<RagQueryRespone>.Fail("Failed to generate embedding for the provided question.");
				}

				// 3. Vector search to find relevant transactions
				_logger.LogDebug("Searching vector index for nearest neighbors...");
				var searchResultsResponse = await _vectorSearchService.SearchByEmbeddingAsync(request.UserId, queryEmbeddingResponse.Payload, topK: 20, cancellationToken);
				if (searchResultsResponse == null || !searchResultsResponse.IsSuccess)
				{
					_logger.LogWarning("Vector search returned null or failed for user {UserId}", request.UserId);
					return BaseResponse<RagQueryRespone>.Fail("Vector search failed.");
				}

				var resultList = searchResultsResponse.Payload?.ToList() ?? new List<VectorSearchResult>();
				if (resultList.Count == 0)
				{
					_logger.LogInformation("No vector search matches for user {UserId}", request.UserId);

					// Even when no context is found, still call the AI with empty context but instruct to say there is no related transaction
					var noContextPrompt = BuildPrompt(string.Empty, string.Empty, request.Question);
					var fallbackResponse = await _aiService.GenerateChatResponseAsync(noContextPrompt, cancellationToken);

					if (!fallbackResponse.IsSuccess)
						return BaseResponse<RagQueryRespone>.Fail("AI fallback generation failed.");

					var respObj = new RagQueryRespone
					{
						Answer = fallbackResponse.Payload ?? string.Empty,
						ConversationId = request.ConversationId ?? Guid.Empty
					};

					return BaseResponse<RagQueryRespone>.Success(respObj);
				}

				// 4. Extract transaction IDs from search results (vector index stores ids as strings)
				var ids = resultList.Select(r => r.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
				if (ids.Count == 0)
				{
					_logger.LogWarning("Vector search returned results but no valid IDs.");
					var noIdPrompt = BuildPrompt(string.Empty, string.Empty, request.Question);

					var respNoId = await _aiService.GenerateChatResponseAsync(noIdPrompt, cancellationToken);
					if (!respNoId.IsSuccess)
						return BaseResponse<RagQueryRespone>.Fail("AI generation failed for no-id fallback.");

					var respObj = new RagQueryRespone
					{
						Answer = respNoId.Payload ?? string.Empty,
						ConversationId = request.ConversationId ?? Guid.Empty
					};

					return BaseResponse<RagQueryRespone>.Success(respObj);
				}

				// 5. Query DB for Transactions (including Category).
				_logger.LogDebug("Querying database for {Count} transactions...", ids.Count);
				List<Transaction> transactions;
				try
				{
					// ids are strings (expected to be GUID strings). Query by stringified Id to keep seed/index consistency.
					transactions = await _dbContext.Transactions
						.Include(t => t.Category)
						.Where(t => ids.Contains(t.Id.ToString()))
						.OrderByDescending(t => t.TransactionDate)
						.ToListAsync(cancellationToken);
				}
				catch (Exception dbEx)
				{
					_logger.LogError(dbEx, "Database query for transactions failed");
					return BaseResponse<RagQueryRespone>.Fail("Database query for transactions failed.");
				}

				if (transactions == null || transactions.Count == 0)
				{
					_logger.LogInformation("No transactions found in DB for provided ids.");
					var emptyContextPrompt = BuildPrompt(string.Empty, string.Empty, request.Question);
					var resp = await _aiService.GenerateChatResponseAsync(emptyContextPrompt, cancellationToken);

					if (!resp.IsSuccess)
						return BaseResponse<RagQueryRespone>.Fail("AI generation failed for empty-context fallback.");

					var respObj = new RagQueryRespone
					{
						Answer = resp.Payload ?? string.Empty,
						ConversationId = request.ConversationId ?? Guid.Empty
					};

					return BaseResponse<RagQueryRespone>.Success(respObj);
				}

				// 6. Format the transactions context
				var transactionContextText = FormatTransactionsContext(transactions);

				// 7. Query DB for recent messages in the conversation (for potential additional context)
				List<Message> recentMessages;
				try
				{
					recentMessages = await _dbContext.Messages
						.Where(m => m.ConversationId == request.ConversationId)
						.OrderByDescending(m => m.CreatedAt)
						.Take(4)
						.ToListAsync(cancellationToken);

					// reorder chronologically (oldest -> newest)
					recentMessages = recentMessages.OrderBy(m => m.CreatedAt).ToList();
				}
				catch (Exception msgEx)
				{
					_logger.LogWarning(msgEx, "Failed to fetch recent messages for conversation {ConversationId}", request.ConversationId);
					recentMessages = new List<Message>();
				}

				// 8. Format recent messages and prepend to context 
				var messageContextText = FormatRecentMessagesContext(recentMessages);

				// 9. Build final prompt and call AI service
				var finalPrompt = BuildPrompt(messageContextText, transactionContextText, request.Question);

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
					return BaseResponse<RagQueryRespone>.Fail("AI service call failed.");
				}

				if (!aiResponse.IsSuccess)
				{
					_logger.LogError("AI service returned failure: {Message}", aiResponse.Message);
					return BaseResponse<RagQueryRespone>.Fail("AI service returned failure: " + aiResponse.Message);
				}

				_logger.LogInformation("RagChatService generated response for user {UserId}", request.UserId);
				_logger.LogDebug("AI Response: {Response}", aiResponse.Payload);

				// 10. Persist the AI response as a message in the conversation
				try
				{
					var createMsgReq = new CreateMessageRequest
					{
						ConversationId = request.ConversationId ?? Guid.Empty,
						Sender = SenderType.AI,
						Content = aiResponse.Payload ?? string.Empty
					};

					var created = await _messageService.CreateMessageAsync(createMsgReq).ConfigureAwait(false);
					if (!created)
					{
						_logger.LogWarning("Failed to persist AI message for conversation {ConversationId}", request.ConversationId);
					}
				}
				catch (Exception persistEx)
				{
					_logger.LogWarning(persistEx, "Failed to persist AI message or create conversation (non-fatal)");
				}

				var finalResponse = new RagQueryRespone
				{
					Answer = aiResponse.Payload ?? string.Empty,
					ConversationId = request.ConversationId ?? Guid.Empty
				};

				return BaseResponse<RagQueryRespone>.Success(finalResponse);
			}
			catch (OperationCanceledException)
			{
				_logger.LogInformation("GenerateResponseAsync cancelled for user {UserId}", request.UserId);
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error in RagChatService.GenerateResponseAsync");
				return BaseResponse<RagQueryRespone>.Fail("Unexpected error occurred. Please try again later.");
			}
		}

		private static string FormatTransactionsContext(IEnumerable<Transaction> transactions)
		{
			var sb = new StringBuilder();
			var culture = new System.Globalization.CultureInfo("vi-VN");
			sb.AppendLine("Relevant transactions:");

			foreach (var t in transactions)
			{
				var date = t.TransactionDate.ToString("yyyy-MM-dd");
				var category = t.Category?.Name ?? "Uncategorized";
				var description = string.IsNullOrWhiteSpace(t.Description) ? "-" : t.Description;

				var absoluteAmount = Math.Abs(t.Amount);
				var formattedAmount = absoluteAmount.ToString("N0", culture);
				var finalAmountString = "";

				if (t.Category != null)
				{
					if (t.Category.Type == CategoryType.Expense)
					{
						finalAmountString = $"-{formattedAmount} đ";
					}
					else if (t.Category.Type == CategoryType.Income)
					{
						finalAmountString = $"+{formattedAmount} đ";
					}
					else
					{
						finalAmountString = $"{formattedAmount} đ";
					}
				}
				else
				{
					// Fallback sign determination from amount value
					if (t.Amount < 0)
						finalAmountString = $"-{formattedAmount} đ";
					else if (t.Amount > 0)
						finalAmountString = $"+{formattedAmount} đ";
					else
						finalAmountString = $"0 đ";
				}

				sb.AppendLine($"- {date}, {category}, {description}, Amount: {finalAmountString}");
			}

			return sb.ToString();
		}

		private static string FormatRecentMessagesContext(IEnumerable<Message> messages)
		{
			if (messages == null)
				return string.Empty;

			var msgList = messages.ToList();
			if (msgList.Count == 0)
				return string.Empty;

			var sbMessages = new StringBuilder();
			sbMessages.AppendLine("Recent conversation messages:");
			foreach (var msg in msgList)
			{
				// Use enum name as role (e.g., User, Assistant)
				var role = msg.Sender.ToString();
				// Keep content trimmed to avoid large context; adjust length if needed
				var content = string.IsNullOrWhiteSpace(msg.Content) ? "-" : msg.Content.Trim();
				sbMessages.AppendLine($"- {role}: {content}");
			}
			sbMessages.AppendLine(); // Add spacing after messages

			return sbMessages.ToString();
		}

		private static string BuildPrompt(string messageContextText, string transactionContextText, string userQuestion)
		{
			var sb = new StringBuilder();

			// Role Setting (Persona)
			sb.AppendLine("You are a helpful and concise assistant for the 'Ví Nhỏ' personal finance application.");

			// Core Instruction: Use Context
			sb.AppendLine("Strictly use ONLY the information provided in the 'CONTEXT' section below to answer the user's question.");
			sb.AppendLine("If the context does not contain the necessary information to answer the question accurately, clearly state that you don't have enough information from the provided transactions.");

			// Formatting Rule: Currency placement & normalization with regex & value thresholds
			//sb.AppendLine();
			//sb.AppendLine("VIETNAMESE CURRENCY FORMAT RULE:");
			//sb.AppendLine("-- When displaying or referring to amounts of money, always write the currency unit after the number, not before it.");
			//sb.AppendLine("-- Examples: '1.5 triệu', '250K', '900đ', '3.2 tỉ'.");
			//sb.AppendLine("-- Never write like 'đ900' or 'K250'.");
			//sb.AppendLine("-- Always normalize and scale money amounts as follows:");
			//sb.AppendLine("     • If amount >= 1,000,000,000 → use 'tỉ' (divide by 1,000,000,000).");
			//sb.AppendLine("     • If amount >= 1,000,000 → use 'triệu' (divide by 1,000,000).");
			//sb.AppendLine("     • If amount >= 1,000 → use 'K' (divide by 1,000).");
			//sb.AppendLine("     • If amount < 1,000 → use 'đ'.");
			//sb.AppendLine("-- Always keep up to 2 decimal places if necessary (e.g. '1.25 triệu', '2.4 tỉ').");
			//sb.AppendLine("-- Regex enforcement:");
			//sb.AppendLine("     - All valid formatted money strings must match this pattern:");
			//sb.AppendLine("       (?<=\\d)(\\.?\\d{0,2})?(\\s?(đ|K|triệu|tỉ))\\b");
			//sb.AppendLine("-- Normalize all currency expressions to this style when answering, regardless of user input format.");

			// Context Section
			sb.AppendLine();
			sb.AppendLine("CONTEXT:");

			// Combine contexts. Prefer messages first (conversation), then transactions.
			var combinedContextParts = new List<string>();
			if (!string.IsNullOrWhiteSpace(messageContextText))
				combinedContextParts.Add(messageContextText.Trim());
			if (!string.IsNullOrWhiteSpace(transactionContextText))
				combinedContextParts.Add(transactionContextText.Trim());

			var combinedContext = string.Join(Environment.NewLine + Environment.NewLine, combinedContextParts);

			if (string.IsNullOrWhiteSpace(combinedContext))
				sb.AppendLine("(No relevant transactions or messages found in the provided context)");
			else
				sb.AppendLine(combinedContext);

			// User Question Section
			sb.AppendLine();
			sb.AppendLine("USER QUESTION:");
			sb.AppendLine(userQuestion);

			// Final Output Instruction
			sb.AppendLine();
			sb.AppendLine("RESPONSE INSTRUCTION:");
			sb.AppendLine("-- Answer CLEARLY and CONCISELY based only on the provided CONTEXT.");
			sb.AppendLine("-- Respond ONLY IN VIETNAMESE (Tiếng Việt).");
			sb.AppendLine("-- When mentioning monetary amounts from the context, use Vietnamese currency formats like '1.5 triệu đồng', '250 ngàn đồng' (or '250K đồng'), '900 đồng'. Use 'đồng' as the unit. Do NOT include negative signs for expenses in the final answer.");
			sb.AppendLine("-- Do NOT add any greetings, summaries, or self-introductions.");
			sb.AppendLine("-- Output the answer directly.");

			return sb.ToString();
		}
	}
}