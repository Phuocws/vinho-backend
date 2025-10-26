namespace vinho_backend.Application.DTOs.Requests.AIs
{
	public class VectorDatapoint
	{
		public string Id { get; set; } = string.Empty;
		public Guid UserId { get; set; }
		public IEnumerable<float> Embedding { get; set; } = [];
	}
}
