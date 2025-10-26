using Google.Apis.Auth.OAuth2;
using System.Text.Json;

namespace vinho_backend.Infrastructure.Helpers
{
	public static class VertexAiHelpers
	{
		public static string? Truncate(string s, int max) => s?.Length > max ? s[..max] + "..." : s;

		public static string? TryGetString(JsonElement el, string propName)
		{
			if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(propName, out var p) && p.ValueKind == JsonValueKind.String)
				return p.GetString();
			return null;
		}

		public static double? TryGetDouble(JsonElement el, string propName)
		{
			if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(propName, out var p) && p.ValueKind == JsonValueKind.Number)
			{
				if (p.TryGetDouble(out var d)) return d;
			}
			return null;
		}

		public static object? JsonElementToObject(JsonElement e)
		{
			return e.ValueKind switch
			{
				JsonValueKind.String => e.GetString(),
				JsonValueKind.Number => e.TryGetInt64(out var l) ? (object)l : e.GetDouble(),
				JsonValueKind.True => true,
				JsonValueKind.False => false,
				JsonValueKind.Object => e.EnumerateObject().ToDictionary(p => p.Name, p => JsonElementToObject(p.Value)),
				JsonValueKind.Array => e.EnumerateArray().Select(JsonElementToObject).ToArray(),
				_ => null
			};
		}

		public static List<float>? TryExtractFloatArray(JsonElement el)
		{
			if (el.ValueKind == JsonValueKind.Array)
			{
				var list = new List<float>();
				foreach (var v in el.EnumerateArray())
				{
					if (v.ValueKind == JsonValueKind.Number && v.TryGetSingle(out var f))
						list.Add(f);
					else if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d))
						list.Add((float)d);
					else if (v.ValueKind == JsonValueKind.String && float.TryParse(v.GetString(), out var fs))
						list.Add(fs);
					else
						return null;
				}
				return list;
			}

			if (el.ValueKind == JsonValueKind.Object)
			{
				foreach (var prop in el.EnumerateObject())
				{
					var candidate = TryExtractFloatArray(prop.Value);
					if (candidate != null && candidate.Count > 0) return candidate;
				}
			}

			return null;
		}

		public static List<float>? FindFirstNumericArray(JsonElement el)
		{
			if (el.ValueKind == JsonValueKind.Array)
				return TryExtractFloatArray(el);

			if (el.ValueKind == JsonValueKind.Object)
			{
				foreach (var p in el.EnumerateObject())
				{
					var found = FindFirstNumericArray(p.Value);
					if (found != null && found.Count > 0) return found;
				}
			}
			return null;
		}

		public static async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
		{
			var credential = await GoogleCredential.GetApplicationDefaultAsync(cancellationToken);
			credential = credential.CreateScoped("https://www.googleapis.com/auth/cloud-platform");
			if (credential is ITokenAccess tokenAccess)
			{
				return await tokenAccess.GetAccessTokenForRequestAsync(null, cancellationToken);
			}
			throw new InvalidOperationException("Credential does not implement ITokenAccess.");
		}
	}
}
