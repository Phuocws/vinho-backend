using GenerativeAI;
using GenerativeAI.Types;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using vinho_backend.Application.DTOs.Requests.Reports;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;

namespace vinho_backend.Infrastructure.Services.AIs
{
	public class VertexAiService : IAIService
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<VertexAiService> _logger;
		private readonly GenerativeModel _model;
		private readonly int _maxOutputTokens;
		private readonly float _temperature;

		public VertexAiService(IConfiguration configuration, ILogger<VertexAiService> logger)
		{
			_configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));

			var projectId = _configuration["VertexAI:ProjectId"];
			var location = _configuration["VertexAI:Location"] ?? "us-central1";
			var modelName = _configuration["VertexAI:Model"] ?? "gemini-2.5-flash";

			var vertexAI = new VertexAI(projectId, location);
			_model = vertexAI.CreateGenerativeModel(modelName);

			_maxOutputTokens = int.TryParse(_configuration["VertexAI:MaxOutputTokens"], out var maxTokens) ? maxTokens : 2000;
			_temperature = float.TryParse(_configuration["VertexAI:Temperature"], out var temp) ? temp : 0.3f;
		}

		public async Task<BaseResponse<string>> GenerateChatResponseAsync(string prompt, CancellationToken cancellationToken = default)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(prompt))
				{
					_logger.LogWarning("GenerateChatResponseAsync called with empty prompt.");
					return BaseResponse<string>.Fail("Prompt is empty.");
				}

				var aiRequest = new GenerateContentRequest
				{
					Contents = new List<Content>
					{
						new Content
						{
							Role = Roles.User,
							Parts = new List<Part> { new Part(prompt) }
						}
					},
					GenerationConfig = new GenerationConfig
					{
						MaxOutputTokens = _maxOutputTokens,
						Temperature = _temperature
					},
					SafetySettings = new List<SafetySetting>
					{
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_HARASSMENT,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						},
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_HATE_SPEECH,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						},
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_SEXUALLY_EXPLICIT,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						},
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_DANGEROUS_CONTENT,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						}
					}
				};

				_logger.LogDebug("Sending chat prompt to Vertex AI:\n---\n{Prompt}\n---", prompt);
				var response = await _model.GenerateContentAsync(aiRequest, cancellationToken);
				_logger.LogDebug("Received raw chat response from Vertex AI:\n---\n{Response}\n---", response);

				var chatText = (response?.Text ?? string.Empty).Trim();
				return BaseResponse<string>.Success(chatText);
			}
			catch (OperationCanceledException)
			{
				_logger.LogInformation("GenerateChatResponseAsync cancelled.");
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Vertex AI chat generation failed");
				return BaseResponse<string>.Fail("Vertex AI chat generation failed.");
			}
		}

		/// <summary>
		/// Generate a concise, actionable suggestion for the report.
		/// The promptTemplate may include placeholders:
		/// {UserId}, {Month}, {TotalIncome}, {TotalExpense}, {CategoriesSummary}, {ExpenseChangePercent}, {BudgetsSummary}
		/// </summary>
		public async Task<BaseResponse<string>> GenerateReportSuggestionAsync(CreateReportRequest request, string promptTemplate, CancellationToken cancellationToken = default)
		{
			try
			{
				var month = request.Month.ToString("yyyy-MM");

				var nextMonthDate = request.Month.ToDateTime(TimeOnly.MinValue).AddMonths(1);
				var nextMonthNameVietnamese = $"tháng {nextMonthDate.Month}";

				// Build categories summary with totals and share %
				var categoriesSummary = new StringBuilder();
				var totalExpense = request.TotalExpense;
				if (request.TopCategories != null && request.TopCategories.Any())
				{
					categoriesSummary.AppendLine("Top spending categories:");
					foreach (var c in request.TopCategories)
					{
						var sharePercent = totalExpense > 0 ? c.Total / totalExpense * 100m : 0m;
						categoriesSummary.AppendLine($"- {c.Category}: {c.Total:F2} ({sharePercent:F0}%)");
					}
				}
				else
				{
					categoriesSummary.AppendLine("No spending recorded this month.");
				}

				// Budgets summary (if any)
				var budgetsSummary = new StringBuilder();
				if (request.Budgets != null && request.Budgets.Count != 0)
				{
					budgetsSummary.AppendLine("Budgets:");
					foreach (var b in request.Budgets)
					{
						budgetsSummary.AppendLine($"- {b.Category}: Spent {b.SpentAmount:F2}/{b.LimitAmount:F2} ({b.SpentPercent:F0}%)");
					}
				}
				else
				{
					budgetsSummary.AppendLine("No budgets set for this month.");
				}

				// Compute expense change vs previous month
				string expenseChangeText;
				if (request.PreviousMonthExpense <= 0)
				{
					if (request.PreviousMonthExpense == 0 && request.TotalExpense > 0)
						expenseChangeText = "Expenses started this month (no expenses previous month).";
					else
						expenseChangeText = "No expense data from previous month.";
				}
				else
				{
					var change = (request.TotalExpense - request.PreviousMonthExpense) / (request.PreviousMonthExpense == 0 ? 1 : request.PreviousMonthExpense) * 100m;
					var sign = change >= 0 ? "+" : string.Empty;
					expenseChangeText = $"Expenses change vs previous month: {sign}{change:F0}%";
				}

				// If caller didn't provide a template, read from configuration
				var template = !string.IsNullOrWhiteSpace(promptTemplate)
					? promptTemplate
					: _configuration["PromptTemplates:MonthlyReport"] ?? string.Empty;

				// Compose final prompt using the template
				var finalPrompt = (template ?? string.Empty)
					.Replace("{NextMonth}", nextMonthNameVietnamese)
					.Replace("{Month}", month)
					.Replace("{TotalIncome}", request.TotalIncome.ToString("F2"))
					.Replace("{TotalExpense}", request.TotalExpense.ToString("F2"))
					.Replace("{CategoriesSummary}", categoriesSummary.ToString().Trim())
					.Replace("{ExpenseChangePercent}", expenseChangeText.Trim())
					.Replace("{BudgetsSummary}", budgetsSummary.ToString().Trim());

				// Fallback if no template provided — use a strong default instruction in Vietnamese
				if (string.IsNullOrWhiteSpace(finalPrompt))
				{
					_logger.LogWarning("Prompt template was empty, using fallback prompt.");
					finalPrompt = $@"
					    You are a concise, practical financial advisor for the app 'Ví Nhỏ'. Analyze the data below.

						**Instructions (Strictly follow):**
						1.  Identify EXACTLY ONE positive point (e.g., good budget management in a category).
						2.  Identify EXACTLY ONE primary area for improvement (e.g., category significantly over budget, or large expense increase vs prior month).
						3.  Based ONLY on the area for improvement, provide 1-2 concrete, actionable recommendations. Be specific (e.g., suggest reducing a category by X% or Y amount).
						4.  Combine these into a single paragraph.
						5.  Format numbers > 1000 using 'K' (e.g., 550.000 -> 550K). When giving recommendations for the future, refer to **{nextMonthNameVietnamese}** instead of 'tháng tới'.

						Data:
						Month: {month}
						Total Income: {request.TotalIncome:F2}
						Total Expense: {request.TotalExpense:F2}
						{expenseChangeText.Trim()}
						{categoriesSummary.ToString().Trim()}
						{budgetsSummary.ToString().Trim()}
						Suggestion:
						-- Respond strictly in Vietnamese (Tiếng Việt). Plain text only. NO greetings, NO lists, NO bullet points, NO self-introduction.
					".Trim();
				}

				// Build request with explicit author roles (API requires a valid role: 'user' or 'model')
				var aiRequest = new GenerateContentRequest
				{
					Contents = new List<Content>
					{
						new Content { Role = Roles.User, Parts = new List<Part> { new Part(finalPrompt) } }
					},
					GenerationConfig = new GenerationConfig
					{
						MaxOutputTokens = _maxOutputTokens,
						Temperature = _temperature
					},
					SafetySettings = new List<SafetySetting>
					{
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_HARASSMENT,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						},
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_HATE_SPEECH,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						},
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_SEXUALLY_EXPLICIT,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						},
						new SafetySetting
						{
							Category = HarmCategory.HARM_CATEGORY_DANGEROUS_CONTENT,
							Threshold = HarmBlockThreshold.BLOCK_LOW_AND_ABOVE
						}
					}
				};
				_logger.LogDebug("Sending prompt to Vertex AI:\n---\n{Prompt}\n---", finalPrompt);
				// Call Vertex AI model
				var response = await _model.GenerateContentAsync(aiRequest, cancellationToken);
				_logger.LogDebug("Received raw response from Vertex AI:\n---\n{Response}\n---", response);
				var suggestion = (response?.Text ?? string.Empty).Trim();

				return BaseResponse<string>.Success(suggestion);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Vertex AI suggestion generation failed for user {UserId} month {Month}", request.UserId, request.Month);
				return BaseResponse<string>.Fail("Vertex AI suggestion generation failed.");
			}
		}
	}
}