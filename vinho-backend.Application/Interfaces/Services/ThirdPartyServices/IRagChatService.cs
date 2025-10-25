namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IRagChatService
	{
		public Task<string> GenerateResponseAsync(string userId, string userQuestion, CancellationToken cancellationToken);
	}
}
