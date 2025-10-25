using vinho_backend.Application.DTOs.Requests.Reports;
using vinho_backend.Domain.Entities;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Infrastructure.Helpers
{
	public static class ReportRequestFactory
	{
		/// <summary>
		/// Build a CreateReportRequest from transactions for the target month and previous month.
		/// Rules:
		/// - If transaction has a Category, use Category.Type to decide income vs expense.
		/// - If no Category, fall back to Amount sign (Amount &lt; 0 => expense).
		/// - Totals are positive numbers (absolute amounts for expenses).
		/// - TopCategories are derived from expense transactions and rounded to 2 decimals.
		/// - Budgets: for each budget provided (should be for same Month), compute spent and percent used.
		/// </summary>
		public static CreateReportRequest Create(
			Guid userId,
			DateOnly month,
			IEnumerable<Transaction> monthTransactions,
			IEnumerable<Transaction>? prevMonthTransactions = null,
			IEnumerable<Budget>? budgets = null)
		{
			monthTransactions ??= Enumerable.Empty<Transaction>();
			prevMonthTransactions ??= Enumerable.Empty<Transaction>();
			budgets ??= Enumerable.Empty<Budget>();

			decimal totalIncome = 0m;
			decimal totalExpense = 0m;

			foreach (var t in monthTransactions)
			{
				if (t.Category != null)
				{
					if (t.Category.Type == CategoryType.Expense)
						totalExpense += Math.Abs(t.Amount);
					else
						totalIncome += Math.Abs(t.Amount);
				}
				else
				{
					if (t.Amount < 0) totalExpense += Math.Abs(t.Amount);
					else totalIncome += t.Amount;
				}
			}

			var expensesByCategory = monthTransactions
				.Where(t => t.Category != null ? t.Category.Type == CategoryType.Expense : t.Amount < 0)
				.GroupBy(t => t.Category != null ? t.Category.Name : "Uncategorized")
				.Select(g => new
				{
					Category = g.Key,
					Total = g.Sum(t => Math.Abs(t.Amount))
				})
				.OrderByDescending(x => x.Total)
				.ToList();

			var topCategories = expensesByCategory
				.Take(5)
				.Select(c => new TopCategoryDto
				{
					Category = c.Category,
					Total = Math.Round(c.Total, 2)
				})
				.ToList();

			decimal prevIncome = 0m;
			decimal prevExpense = 0m;
			foreach (var t in prevMonthTransactions)
			{
				if (t.Category != null)
				{
					if (t.Category.Type == CategoryType.Expense) prevExpense += Math.Abs(t.Amount);
					else prevIncome += Math.Abs(t.Amount);
				}
				else
				{
					if (t.Amount < 0) prevExpense += Math.Abs(t.Amount);
					else prevIncome += t.Amount;
				}
			}

			// Build budget DTOs: match budget.Category (navigation) or use CategoryId to find spent amount
			var budgetDtos = new List<BudgetDto>();
			var expensesGroupedByCategoryId = monthTransactions
				.Where(t => t.Category != null ? t.Category.Type == CategoryType.Expense : t.Amount < 0)
				.GroupBy(t => t.Category != null ? t.Category.Id : Guid.Empty)
				.ToDictionary(g => g.Key, g => g.Sum(t => Math.Abs(t.Amount)));

			foreach (var b in budgets)
			{
				// Skip budgets that are not for this user/month (factory contract expects caller to filter but be defensive)
				if (b.UserId != userId || b.Month != month) continue;

				var catName = b.Category?.Name ?? "Uncategorized";
				var spent = 0m;
				if (b.Category != null)
				{
					expensesGroupedByCategoryId.TryGetValue(b.Category.Id, out spent);
				}
				else
				{
					// If no category loaded, try match by CategoryId property
					expensesGroupedByCategoryId.TryGetValue(b.CategoryId, out spent);
				}

				var percent = b.LimitAmount > 0 ? Math.Round((spent / b.LimitAmount) * 100m, 0) : 0m;

				budgetDtos.Add(new BudgetDto
				{
					Category = catName,
					LimitAmount = Math.Round(b.LimitAmount, 2),
					SpentAmount = Math.Round(spent, 2),
					SpentPercent = percent
				});
			}

			return new CreateReportRequest
			{
				UserId = userId,
				Month = month,
				TotalIncome = Math.Round(totalIncome, 2),
				TotalExpense = Math.Round(totalExpense, 2),
				TopCategories = topCategories,
				PreviousMonthIncome = Math.Round(prevIncome, 2),
				PreviousMonthExpense = Math.Round(prevExpense, 2),
				Budgets = budgetDtos
			};
		}
	}
}
