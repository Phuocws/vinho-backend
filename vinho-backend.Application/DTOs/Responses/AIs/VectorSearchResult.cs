namespace vinho_backend.Application.DTOs.Responses.AIs
{
	/// <summary>
	/// Lightweight search result. Distance semantics come from the index (lower may mean better depending on configured metric).
	/// </summary>
	public class VectorSearchResult
	{
		public string Id { get; set; } = string.Empty;
		public double ScoreOrDistance { get; set; }
		public IDictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
	}
}
