public interface ITextGenerator
{
	bool IsReady { get; }
	string Generate(string prompt, int maxTokens = 1024);
}
