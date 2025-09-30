// using 追加
using System.Text;
using System.Text.Json;

public class OllamaRunner : ITextGenerator
{
	private readonly HttpClient _http;
	private readonly string _host;
	private readonly string _model;
	private readonly int _timeoutSeconds;

	public bool IsReady => true;

	public OllamaRunner(IConfiguration cfg)
	{
		_host = cfg["Ollama:Host"] ?? "http://127.0.0.1:11434";
		_model = cfg["Ollama:Model"] ?? "qwen2.5-coder:7b";
		_timeoutSeconds = int.TryParse(cfg["Ollama:TimeoutSeconds"], out var t) ? t : 600;

		_http = new HttpClient();
		// ★ HttpClient 自体は無期限に
		_http.Timeout = Timeout.InfiniteTimeSpan;
	}

	public string Generate(string prompt, int maxTokens = 4096)
	{
		// リトライ（最大2回）
		var attempts = 0;
		var delay = 1500;

		while (true)
		{
			try
			{
				using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));
				var req = new HttpRequestMessage(HttpMethod.Post, $"{_host}/api/generate");
				var body = new
				{
					model = _model,
					prompt = prompt,
					stream = false, // ★ まずは非ストリームでシンプルに
					options = new
					{
						temperature = 0.2,
						top_p = 0.9,
						repeat_penalty = 1.05,
						num_ctx = 4096,     // 十分なコンテキスト
						top_k = 40
					}
				};
				req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

				using var resp = _http.Send(req, cts.Token);
				resp.EnsureSuccessStatusCode();
				var json = resp.Content.ReadAsStringAsync(cts.Token).Result;

				// Ollama /api/generate の非ストリーム応答:
				// { "model":"...", "created_at":"...", "response":".....", ... }
				using var doc = JsonDocument.Parse(json);
				if (doc.RootElement.TryGetProperty("response", out var r))
					return r.GetString() ?? "";

				// 予期しない形式でもとりあえず返す
				return json;
			}
			catch (TaskCanceledException ex)
			{
				attempts++;
				if (attempts >= 2) throw new Exception($"Ollama timeout after {_timeoutSeconds}s * {attempts}: {ex.Message}", ex);
				Thread.Sleep(delay);
				delay *= 2;
			}
			catch (HttpRequestException ex)
			{
				attempts++;
				if (attempts >= 2) throw;
				Thread.Sleep(delay);
				delay *= 2;
			}
		}
	}
}
