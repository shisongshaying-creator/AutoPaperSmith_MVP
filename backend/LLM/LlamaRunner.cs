// LLamaSharp 0.25.0 環境では API 差異が大きいため、まずはスタブで IsReady=false。
// 後で 0.25.0 対応版を入れる場合も、この ITextGenerator を実装するだけでOK。
public class LlamaRunner : ITextGenerator
{
	private readonly string _modelPath;
	public bool IsReady => false; // 現時点は未使用（フォールバックか Ollama を使う）

	public LlamaRunner(IConfiguration cfg)
	{
		_modelPath = cfg["LLM:ModelPath"] ?? "";
	}

	public string Generate(string prompt, int maxTokens = 1024)
		=> throw new InvalidOperationException("LLM（LLamaSharp）は未設定です。Ollama かフォールバックを使用します。");
}
