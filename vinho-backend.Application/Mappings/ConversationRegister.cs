using Mapster;
using vinho_backend.Application.DTOs.Requests.Conversations;
using vinho_backend.Application.DTOs.Responses.Conversations;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class ConversationRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<Conversation, GetConversationResponse>()
				.Map(dest => dest.Id, src => src.Id)
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.Title, src => src.Title)
				.Map(dest => dest.CreatedAt, src => src.CreatedAt.ToString("o"))
				.Map(dest => dest.UpdatedAt, src => src.UpdatedAt.ToString("o"));
			config.NewConfig<CreateConversationRequest, Conversation>()
				.Map(dest => dest.Id, src => Guid.NewGuid())
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.Title, src => src.Title);
		}
	}
}
