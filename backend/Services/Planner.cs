// backend/Services/Planner.cs（上書き）
public record PlanOutput(
	List<(string Path, string Kind)> Files,
	Dictionary<string, object> PluginYml
);

public class Planner
{
	private readonly IntentDetector _detector;
	private readonly IEnumerable<IFeature> _features;

	public Planner(IntentDetector detector, IEnumerable<IFeature> features)
	{ _detector = detector; _features = features; }

	public PlanOutput MakePlan(ParsedSpec spec)
	{
		var basePath = spec.PackageName.Replace('.', '/');

		// 常に Main は作る
		var files = new List<(string Path, string Kind)>
		{
			($"src/main/java/{basePath}/Main.java", "core-main")
		};

		// Feature を選択
		var picked = _detector.PickFeatures(spec, _features);
		foreach (var f in picked)
			files.AddRange(f.Plan(spec));

		// 未対応のコマンドは GenericCommand で埋める
		if (!picked.Any(p => p is WarpFeature) && spec.Commands.Contains("warp"))
		{
			// warp をGenericで作る必要はない（WarpFeatureが担当）。既に除外済み。
		}

		// plugin.yml を構築
		var yml = new Dictionary<string, object>
		{
			["name"] = spec.PluginName,
			["main"] = $"{spec.PackageName}.Main",
			["version"] = "1.0.0",
			["api-version"] = "1.20",
			["commands"] = new Dictionary<string, object>(),
			["permissions"] = new Dictionary<string, object>()
		};

		foreach (var f in picked) f.ContributePluginYml(spec, yml);

		// commands に Spec で列挙されたが Feature で触られていないものをスタブ登録
		var cmdsDict = (Dictionary<string, object>)yml["commands"];
		foreach (var c in spec.Commands)
			if (!cmdsDict.ContainsKey(c))
				cmdsDict[c] = new Dictionary<string, object>
				{
					["description"] = $"{c} (auto-generated stub)",
					["usage"] = $"/{c}"
				};

		// GenericCommand のファイルも追加（Featureとして別クラス）
		files.AddRange(new GenericCommandFeature().Plan(spec)
			.Where(tuple => !files.Any(x => x.Path == tuple.Path))); // 重複避け

		return new(files, yml);
	}
}
