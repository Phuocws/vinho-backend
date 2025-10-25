using Mapster;
using vinho_backend.Application.DTOs.Requests.Transactions;
using vinho_backend.Application.DTOs.Responses.Transactions;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class TransactionRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<UpdateTransactionRequest, Transaction>()
				.Map(dest => dest.Amount, src => src.Amount)
				.Map(dest => dest.TransactionDate, src => src.TransactionDate)
				.Map(dest => dest.Description, src => src.Description)
				.Map(dest => dest.CategoryId, src => src.CategoryId)
				.Map(dest => dest.IsAddedToReports, src => src.IsAddedToReports)
				.Map(dest => dest.IsNotificationEnabled, src => src.IsNotificationEnabled)
				.Map(dest => dest.NotificationSentAt, src => src.NotificationSentAt);

			config.NewConfig<CreateTransactionRequest, Transaction>()
				.Map(dest => dest.Id, src => Guid.NewGuid())
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.Amount, src => src.Amount)
				.Map(dest => dest.TransactionDate, src => src.TransactionDate)
				.Map(dest => dest.Description, src => src.Description)
				.Map(dest => dest.CategoryId, src => src.CategoryId)
				.Map(dest => dest.IsAddedToReports, src => src.IsAddedToReports)
				.Map(dest => dest.NotificationSentAt, src => src.NotificationSentAt)
				.Map(dest => dest.IsNotificationEnabled, src => src.IsNotificationEnabled);

			config.NewConfig<Transaction, GetTransactionResponse>()
				.Map(dest => dest.Id, src => src.Id)
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.CategoryId, src => src.CategoryId)
				.Map(dest => dest.Amount, src => src.Amount)
				.Map(dest => dest.TransactionDate, src => src.TransactionDate)
				.Map(dest => dest.Description, src => src.Description)
				.Map(dest => dest.IsAddedToReports, src => src.IsAddedToReports)
				.Map(dest => dest.NotificationSentAt, src => src.NotificationSentAt)
				.Map(dest => dest.IsNotificationEnabled, src => src.IsNotificationEnabled);
		}
	}
}
