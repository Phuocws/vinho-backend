using Mapster;
using vinho_backend.Application.DTOs.Requests.Messages;
using vinho_backend.Application.DTOs.Responses.Messages;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class MessageRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<Message, GetMessageResponse>()
				.Map(dest => dest.Id, src => src.Id)
				.Map(dest => dest.ConversationId, src => src.ConversationId)
				.Map(dest => dest.Sender, src => src.Sender)
				.Map(dest => dest.Content, src => src.Content)
				.Map(dest => dest.CreatedAt, src => src.CreatedAt.ToString("o"))
				.Map(dest => dest.UpdatedAt, src => src.UpdatedAt.ToString("o"));
			config.NewConfig<CreateMessageRequest, Message>()
				.Map(dest => dest.Id, src => Guid.NewGuid())
				.Map(dest => dest.ConversationId, src => src.ConversationId)
				.Map(dest => dest.Sender, src => src.Sender)
				.Map(dest => dest.Content, src => src.Content);
		}
	}
}
