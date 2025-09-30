// backend/Models/FeatureContracts.cs
public interface IFeature
{
	string Name { get; }
	bool Match(ParsedSpec spec);                              // このFeatureが必要か？
	IEnumerable<(string Path, string Kind)> Plan(ParsedSpec spec); // 生成ファイル
	void ContributePluginYml(ParsedSpec spec, Dictionary<string, object> pluginYml);
	string Generate(string kind, ParsedSpec spec, string fqn, string simpleName); // Javaコード
}
