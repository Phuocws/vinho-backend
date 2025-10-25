using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class VectorsController : ControllerBase
	{
		private readonly IVectorSearchService _vectorSearchService;
		private readonly IEmbeddingService _embeddingService;

		public VectorsController(IVectorSearchService vectorSearchService, IEmbeddingService embeddingService)
		{
			_vectorSearchService = vectorSearchService;
			_embeddingService = embeddingService;
		}

		public class SearchByEmbeddingRequest
		{
			// Provide either Embedding (preferred) OR Text
			public List<float>? Embedding { get; set; }
			public string? Text { get; set; }
			public int TopK { get; set; } = 5;
		}

		[HttpPost("search")]
		public async Task<ActionResult<IEnumerable<VectorSearchResult>>> Search([FromBody] SearchByEmbeddingRequest request, CancellationToken cancellationToken)
		{
			if ((request.Embedding == null || request.Embedding.Count == 0) && string.IsNullOrWhiteSpace(request.Text))
				return BadRequest("Provide either 'Embedding' (array of floats) or 'Text'.");

			// If no embedding provided, generate one
			IEnumerable<float> embedding;
			if (request.Embedding != null && request.Embedding.Count > 0)
			{
				embedding = request.Embedding;
			}
			else
			{
				var emb = await _embeddingService.GetEmbeddingAsync(request.Text!, cancellationToken);
				if (emb == null || emb.Count == 0)
					return StatusCode(503, "Failed to generate embedding for provided text.");
				embedding = emb;
			}

			var results = await _vectorSearchService.SearchByEmbeddingAsync(embedding, request.TopK, cancellationToken);
			return Ok(results);
		}
	}
}
