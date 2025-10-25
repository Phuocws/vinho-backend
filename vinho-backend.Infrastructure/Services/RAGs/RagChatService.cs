using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Domain.Entities;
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

		public RagChatService(
			IEmbeddingService embeddingService,
			IVectorSearchService vectorSearchService,
			IAIService aiService,
			ViNhoDBContext dbContext,
			ILogger<RagChatService> logger)
		{
			_embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
			_vectorSearchService = vectorSearchService ?? throw new ArgumentNullException(nameof(vectorSearchService));
			_aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
			_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
		}

		public async Task<string> GenerateResponseAsync(string userId, string userQuestion, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(userQuestion))
				throw new ArgumentException("userQuestion must be provided", nameof(userQuestion));

			_logger.LogInformation("RagChatService: GenerateResponseAsync called for user {UserId}. Question: {Question}", userId, userQuestion);

			try
			{
				// 1. Create embedding for the question
				_logger.LogDebug("Generating embedding for user question...");
				var queryEmbedding = await _embeddingService.GetEmbeddingAsync(userQuestion, cancellationToken);
				if (queryEmbedding == null || queryEmbedding.Count == 0)
				{
					_logger.LogWarning("Embedding generation returned null/empty for user {UserId}", userId);
					return "Xin lỗi, tôi không thể xử lý câu hỏi của bạn ngay bây giờ (lỗi tạo embedding).";
				}

				// 2. Vector search to find relevant transactions
				_logger.LogDebug("Searching vector index for nearest neighbors...");
				var searchResults = await _vectorSearchService.SearchByEmbeddingAsync(queryEmbedding, topK: 5, cancellationToken);
				if (searchResults == null)
				{
					_logger.LogWarning("Vector search returned null for user {UserId}", userId);
					return "Xin lỗi, tôi không thể tìm thấy thông tin liên quan.";
				}

				var resultList = searchResults.ToList();
				if (resultList.Count == 0)
				{
					_logger.LogInformation("No vector search matches for user {UserId}", userId);
					// Even when no context is found, still call the AI with empty context but instruct to say there is no related transaction
					var noContextPrompt = BuildPrompt(string.Empty, userQuestion);
					var fallbackResponse = await _aiService.GenerateChatResponseAsync(noContextPrompt, cancellationToken);
					_logger.LogInformation("AI fallback response generated for user {UserId}", userId);
					return fallbackResponse ?? "Xin lỗi, tôi không thể trả lời câu hỏi này vào lúc này.";
				}

				// 3. Extract transaction IDs from search results
				var ids = resultList.Select(r => r.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
				if (!ids.Any())
				{
					_logger.LogWarning("Vector search returned results but no valid IDs.");
					var noIdPrompt = BuildPrompt(string.Empty, userQuestion);
					var respNoId = await _aiService.GenerateChatResponseAsync(noIdPrompt, cancellationToken);
					return respNoId ?? "Xin lỗi, tôi không thể trả lời câu hỏi này vào lúc này.";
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
					return "Xin lỗi, có lỗi khi truy xuất dữ liệu giao dịch.";
				}

				if (transactions == null || transactions.Count == 0)
				{
					_logger.LogInformation("No transactions found in DB for provided ids.");
					var emptyContextPrompt = BuildPrompt(string.Empty, userQuestion);
					var resp = await _aiService.GenerateChatResponseAsync(emptyContextPrompt, cancellationToken);
					return resp ?? "Xin lỗi, tôi không thể tìm thấy giao dịch liên quan.";
				}

				// 5. Format the context text
				var contextText = FormatTransactionsContext(transactions);

				// 6. Build final prompt and call AI service
				var finalPrompt = BuildPrompt(contextText, userQuestion);

				_logger.LogDebug("Calling AI service with assembled prompt...");
				string aiResponse;
				try
				{
					aiResponse = await _aiService.GenerateChatResponseAsync(finalPrompt, cancellationToken)
						.ConfigureAwait(false);
				}
				catch (Exception aiEx)
				{
					_logger.LogError(aiEx, "AI service call failed");
					return "Xin lỗi, lỗi khi gọi dịch vụ AI để tạo phản hồi.";
				}

				_logger.LogInformation("RagChatService generated response for user {UserId}", userId);
				_logger.LogDebug("AI Response: {Response}", aiResponse);

				return aiResponse ?? string.Empty;
			}
			catch (OperationCanceledException)
			{
				_logger.LogInformation("GenerateResponseAsync cancelled for user {UserId}", userId);
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error in RagChatService.GenerateResponseAsync");
				return "Xin lỗi, đã có lỗi không mong muốn. Vui lòng thử lại sau.";
			}
		}

		private static string FormatTransactionsContext(IEnumerable<Transaction> transactions)
		{
			var sb = new StringBuilder();
			sb.AppendLine("Các giao dịch liên quan:");
			foreach (var t in transactions)
			{
				// Adjust property names if your Transaction model uses different names.
				var date = t.TransactionDate.ToString("yyyy-MM-dd");
				var category = t.Category?.Name ?? "Không có loại";
				var description = string.IsNullOrWhiteSpace(t.Description) ? "-" : t.Description;
				var amount = t.Amount.ToString("C"); // culture-specific; adjust if needed
				sb.AppendLine($"- {date}, {category}, {description}, {amount} (Id: {t.Id})");
			}
			return sb.ToString();
		}

		private static string BuildPrompt(string contextText, string userQuestion)
		{
			var sb = new StringBuilder();
			sb.AppendLine("You are a helpful assistant for the 'Ví Nhỏ' personal finance application.");
			sb.AppendLine("Bạn chỉ trả lời bằng TIẾNG VIỆT.");
			sb.AppendLine("Chỉ sử dụng thông tin có trong phần 'CONTEXT' dưới đây để trả lời câu hỏi nếu có thể. Nếu thông tin không đủ, hãy nói rõ bạn không có đủ thông tin.");
			sb.AppendLine();
			sb.AppendLine("CONTEXT:");
			if (string.IsNullOrWhiteSpace(contextText))
				sb.AppendLine("(Không có giao dịch liên quan)");
			else
				sb.AppendLine(contextText);
			sb.AppendLine();
			sb.AppendLine("USER QUESTION:");
			sb.AppendLine(userQuestion);
			sb.AppendLine();
			sb.AppendLine("INSTRUCTION: Trả lời ngắn gọn, rõ ràng, hành động hoặc đề xuất (nếu có) và luôn trả lời bằng tiếng Việt.");
			return sb.ToString();
		}
	}

	// NOTE:
	// The code assumes you have the following domain types in your project:
	// - ApplicationDbContext with a DbSet<Transaction> Transactions
	// - Transaction entity with at least: string Id, DateTime Date, decimal Amount, string Description and navigation Category { Name }
	// Adjust property names and namespaces accordingly if your model differs.
}