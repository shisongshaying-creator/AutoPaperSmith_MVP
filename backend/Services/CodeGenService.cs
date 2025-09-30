// backend/Services/CodeGenService.cs
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Linq;

public class CodeGenService
{
	private readonly IEnumerable<ITextGenerator> _gens;
	public CodeGenService(IEnumerable<ITextGenerator> gens) { _gens = gens; }

	private ITextGenerator? PickReadyGen() => _gens.FirstOrDefault(g => g.IsReady);

	// ====== 公開API（互換） ======

	// 既存の呼び出し互換：ParsedSpec から最終的なマニフェストを生成（内部で 1)正規化→2)設計→3)実装）
	public AiManifest GenerateManifestFromSpec(ParsedSpec spec)
	{
		var norm = NormalizeSpec(spec);
		var plan = GenerateDesign(norm);
		var mani = ImplementManifest(norm, plan);
		EnsurePluginYml(norm, mani);
		return mani;
	}

	// javac 失敗時の自己修正（精度重視プロンプト）
	public AiManifest RepairManifest(AiManifest current, string javacErrors, ParsedSpec spec)
	{
		var gen = PickReadyGen();
		if (gen == null) return current;

		// 可能なら Spec を再正規化してヒントを与える
		NormalizedSpec? norm = null;
		try { norm = NormalizeSpec(spec); } catch { }

		var prompt = BuildRepairPrompt(current, javacErrors, norm, spec);
		var raw = gen.Generate(prompt, 4096);
		var json = ExtractJson(raw);
		if (string.IsNullOrWhiteSpace(json)) return current;
		json = RepairJson(json);

		try
		{
			var manifest = JsonSerializer.Deserialize<AiManifest>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? current;
			foreach (var f in manifest.Files)
			{
				f.Content = Clean(f.Content);
				if (f.Path.EndsWith(".java", StringComparison.OrdinalIgnoreCase))
					f.Content = EnsureImports(f.Content);
			}
			EnsurePluginYml(norm ?? new NormalizedSpec { PluginName = spec.PluginName, PackageName = spec.PackageName }, manifest);
			return manifest;
		}
		catch { return current; }
	}

	// ====== 多段パイプライン ======

	// 1) 雑な自然文/JSON Spec を AI で正規化（精度重視）
	public NormalizedSpec NormalizeSpec(ParsedSpec spec)
	{
		var gen = PickReadyGen();
		if (gen == null)
		{
			// LLMなしフォールバック（最低限）
			return new NormalizedSpec
			{
				PluginName = spec.PluginName,
				PackageName = spec.PackageName,
				Description = spec.SpecText,
				ApiVersion = "1.20",
				JavaVersion = 17,
				Commands = spec.Commands.Select(c => new NormalizedCommand { Name = c, Usage = $"/{c}" }).ToList(),
				Permissions = spec.Permissions
			};
		}

		var prompt = BuildNormalizePrompt(spec);
		var raw = gen.Generate(prompt, 4096);
		var json = ExtractJson(raw);

		// 失敗時は最低限フォールバック
		if (string.IsNullOrWhiteSpace(json))
		{
			return new NormalizedSpec
			{
				PluginName = spec.PluginName,
				PackageName = spec.PackageName,
				Description = spec.SpecText,
				ApiVersion = "1.20",
				JavaVersion = 17
			};
		}

		var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
		var norm = JsonSerializer.Deserialize<NormalizedSpec>(json, options) ?? new NormalizedSpec();
		// 補完
		if (string.IsNullOrWhiteSpace(norm.PluginName)) norm.PluginName = spec.PluginName;
		if (string.IsNullOrWhiteSpace(norm.PackageName)) norm.PackageName = spec.PackageName;
		if (norm.JavaVersion == 0) norm.JavaVersion = 17;
		if (string.IsNullOrWhiteSpace(norm.ApiVersion)) norm.ApiVersion = "1.20";

		if (!string.IsNullOrWhiteSpace(spec.SpecText))
		{
			var mName = Regex.Match(spec.SpecText, @"プラグイン名\s*[:：]\s*([A-Za-z0-9_\-]+)");
			if (mName.Success) norm.PluginName = mName.Groups[1].Value.Trim();

			var mPkg = Regex.Match(spec.SpecText, @"パッケージ\s*[:：]\s*([A-Za-z0-9_.]+)");
			if (mPkg.Success) norm.PackageName = mPkg.Groups[1].Value.Trim();
		}
		return norm;
	}

	// 2) 正規化 Spec からクラス設計を AI で作る
	public DesignPlan GenerateDesign(NormalizedSpec norm)
	{
		var gen = PickReadyGen();
		if (gen == null) return FallbackDesign(norm);

		var prompt = BuildDesignPrompt(norm);
		var raw = gen.Generate(prompt, 4096);
		var json = ExtractJson(raw);
		if (string.IsNullOrWhiteSpace(json)) return FallbackDesign(norm);

		try
		{
			var plan = JsonSerializer.Deserialize<DesignPlan>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? FallbackDesign(norm);
			if (plan.Files == null || plan.Files.Count == 0) return FallbackDesign(norm);
			return plan;
		}
		catch
		{
			return FallbackDesign(norm);
		}
	}

	// 3) 設計に従って Java / plugin.yml を AI で実装
	public AiManifest ImplementManifest(NormalizedSpec n, DesignPlan plan)
	{
		var gen = PickReadyGen();
		if (gen == null) return FallbackManifest(n);

		var mani = new AiManifest
		{
			Plugin = new PluginInfo
			{
				Name = n.PluginName,
				Main = plan.MainClassFqn,
				Version = "1.0.0",
				ApiVersion = n.ApiVersion
			},
			Files = plan.Files.Select(f => new AiFile { Path = f.Path, Content = "" }).ToList()
		};

		foreach (var f in mani.Files)
		{
			// ファイルごとに生成（小さく・確実に）
			var prompt = BuildImplementSingleFilePrompt(n, plan, f.Path);
			var raw = gen.Generate(prompt, 4096);

			// 1) まず JSON として { "path": "...", "content": "..." } を抜く
			var json = ExtractJson(raw);
			json = RepairJson(json);

			AiFile? one = null;
			try
			{
				one = JsonSerializer.Deserialize<AiFile>(json, new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});
			}
			catch
			{
				// 2) JSON で取れなければ、raw 全体を content とみなす（保険）
				one = new AiFile { Path = f.Path, Content = raw };

				var head = json.Length > 400 ? json[..400] : json;
				var tail = json.Length > 800 ? json[^400..] : "";
				// job はスコープ外なら Console に
				Console.WriteLine("JSON parse failed (single-file). head=" + head);
				Console.WriteLine("tail=" + tail);
				throw;
			}

			var content = Clean(one?.Content ?? "");
			if (f.Path.EndsWith(".java", StringComparison.OrdinalIgnoreCase))
				content = EnsureImports(content);

			f.Content = content;
		}

		EnsurePluginYml(n, mani);
		return mani;
	}

	private static string BuildImplementSingleFilePrompt(NormalizedSpec n, DesignPlan plan, string targetPath)
	{
		var sb = new StringBuilder();
		sb.AppendLine("Implement ONLY ONE file for a Paper 1.20.1 plugin (Java 17).");
		sb.AppendLine("Return ONLY compact JSON: { \"path\": string, \"content\": string }");
		sb.AppendLine("Rules:");
		sb.AppendLine("- Use only Bukkit/Paper 1.20.1 APIs.");
		sb.AppendLine("- If spec implies chat mute, handle AsyncPlayerChatEvent and cancel for muted players.");
		sb.AppendLine("- Ensure package name matches path. No markdown fences, no comments.");
		sb.AppendLine("- Escape all quotes/newlines correctly so JSON is valid.");
		sb.AppendLine();
		sb.AppendLine("NormalizedSpec:");
		sb.AppendLine(JsonSerializer.Serialize(n));
		sb.AppendLine();
		sb.AppendLine("DesignPlan:");
		sb.AppendLine(JsonSerializer.Serialize(plan));
		sb.AppendLine();
		sb.AppendLine($"TargetPath: {targetPath}");
		return sb.ToString();
	}

	// ====== Prompt builders（精度重視） ======

	private static string BuildNormalizePrompt(ParsedSpec spec)
	{
		var sb = new StringBuilder();
		sb.AppendLine("You are a senior Bukkit/Paper plugin designer.");
		sb.AppendLine("Task: Normalize the following messy spec (NL or partial JSON) into a precise JSON object for a Paper 1.20.1 plugin with Java 17.");
		sb.AppendLine("Rules:");
		sb.AppendLine("- Output ONLY a JSON object (no markdown, no comments).");
		sb.AppendLine("- Fill missing reasonable defaults, but NEVER invent APIs not in Bukkit/Paper 1.20.1.");
		sb.AppendLine("- Schema:");
		sb.AppendLine("{");
		sb.AppendLine("  \"pluginName\": string,");
		sb.AppendLine("  \"packageName\": string,");
		sb.AppendLine("  \"description\": string?,");
		sb.AppendLine("  \"apiVersion\": string,  // e.g., \"1.20\"");
		sb.AppendLine("  \"javaVersion\": number, // 17");
		sb.AppendLine("  \"storagePath\": string?, // e.g., plugins/<Plugin>/data.yml");
		sb.AppendLine("  \"commands\": [ {");
		sb.AppendLine("     \"name\": string, \"aliases\": [string]?, \"usage\": string?, \"permission\": string?, \"behavior\": string?");
		sb.AppendLine("  } ],");
		sb.AppendLine("  \"events\": [ {");
		sb.AppendLine("     \"event\": string, \"behavior\": string?, \"oncePerPlayer\": boolean");
		sb.AppendLine("  } ],");
		sb.AppendLine("  \"permissions\": [ string ]");
		sb.AppendLine("}");
		sb.AppendLine();
		sb.AppendLine($"GivenPluginName: {spec.PluginName}");
		sb.AppendLine($"GivenPackageName: {spec.PackageName}");
		sb.AppendLine("SpecText:");
		sb.AppendLine(spec.SpecText ?? "");
		return sb.ToString();
	}

	private static string BuildDesignPrompt(NormalizedSpec n)
	{
		var sb = new StringBuilder();
		sb.AppendLine("Design classes and files for a Paper 1.20.1 plugin (Java 17) that satisfies the normalized spec.");
		sb.AppendLine("Return ONLY JSON with schema:");
		sb.AppendLine("{ \"mainClassFqn\": string, \"files\": [ { \"path\": string, \"role\": string } ] }");
		sb.AppendLine("- Include at least: Main.java, plugin.yml, one class per command/event, and utils for storage if needed.");
		sb.AppendLine("- Use package path under src/main/java and plugin.yml under src/main/resources.");
		sb.AppendLine();
		sb.AppendLine("NormalizedSpec JSON:");
		sb.AppendLine(JsonSerializer.Serialize(n));
		return sb.ToString();
	}

	private static string BuildImplementPrompt(NormalizedSpec n, DesignPlan plan)
	{
		var sb = new StringBuilder();
		sb.AppendLine("Implement the following design for a Paper 1.20.1 plugin in Java 17.");
		sb.AppendLine("Output ONLY a JSON manifest with schema:");
		sb.AppendLine("{ \"plugin\": {\"name\": string, \"main\": string, \"version\": string, \"apiVersion\": string},");
		sb.AppendLine("  \"files\": [ { \"path\": string, \"content\": string } ] }");
		sb.AppendLine("STRICT rules for accuracy:");
		sb.AppendLine("- Use Bukkit/Paper API available in 1.20.1 only.");
		sb.AppendLine("- No Adventure types unless you import from Paper's bundled API, but prefer plain Bukkit (ChatColor, sendMessage, etc.).");
		sb.AppendLine("- Use YAML storage via Bukkit YamlConfiguration if storagePath is provided.");
		sb.AppendLine("- Commands, permissions, and events MUST match the normalized spec.");
		sb.AppendLine("- Ensure code compiles with javac (Java 17). No external libraries.");
		sb.AppendLine("- No markdown fences. No comments outside JSON.");
		sb.AppendLine("- If the spec says 'mute chat' or similar, implement a Listener for AsyncPlayerChatEvent and cancel when the player is muted.");
		sb.AppendLine();
		sb.AppendLine("NormalizedSpec:");
		sb.AppendLine(JsonSerializer.Serialize(n));
		sb.AppendLine();
		sb.AppendLine("DesignPlan:");
		sb.AppendLine(JsonSerializer.Serialize(plan));
		return sb.ToString();
	}

	private static string BuildRepairPrompt(AiManifest current, string errors, NormalizedSpec? norm, ParsedSpec? raw)
	{
		var sb = new StringBuilder();
		sb.AppendLine("You produced a manifest for a Paper 1.20.1 plugin (Java 17), but javac failed.");
		sb.AppendLine("Fix all issues and return ONLY a corrected manifest JSON (same schema).");
		sb.AppendLine("- Avoid non-existing classes/methods. Prefer Bukkit APIs.");
		sb.AppendLine("- Ensure imports and package names are consistent.");
		sb.AppendLine("- Ensure plugin.yml matches commands/permissions used.");
		sb.AppendLine();
		if (norm != null)
		{
			sb.AppendLine("NormalizedSpec:");
			sb.AppendLine(JsonSerializer.Serialize(norm));
		}
		if (raw?.SpecText != null)
		{
			sb.AppendLine("OriginalSpecText:");
			sb.AppendLine(raw.SpecText);
		}
		sb.AppendLine("CurrentManifest:");
		sb.AppendLine(JsonSerializer.Serialize(current));
		sb.AppendLine();
		sb.AppendLine("JavacErrors:");
		sb.AppendLine(errors);
		return sb.ToString();
	}

	// --- JSON 抽出前処理 & 修復 ---

	private static string PreSanitizeJson(string s)
	{
		if (string.IsNullOrWhiteSpace(s)) return "";
		var t = s.Trim()
			.TrimStart('\uFEFF') // BOM
			.Replace("\r\n", "\n");

		// コードフェンス/言語タグ除去
		if (t.StartsWith("```")) t = t.Trim('`');
		if (t.StartsWith("json\n", StringComparison.OrdinalIgnoreCase)) t = t.Substring(5);
		if (t.StartsWith("javascript\n", StringComparison.OrdinalIgnoreCase)) t = t.Substring(11);

		// ストリームや説明文が混じる場合に備え、最初の { から最後の } で抜き出し
		var i = t.IndexOf('{'); var j = t.LastIndexOf('}');
		if (i >= 0 && j > i) t = t.Substring(i, j - i + 1);

		// diff 断片（行頭の + / -）やコメント行を除去
		var lines = t.Split('\n');
		var cleaned = new List<string>(lines.Length);
		foreach (var line in lines)
		{
			var l = line;
			// 行頭 diff 記号: "+ ..." / "- ..."
			if (l.Length > 0 && (l[0] == '+' || l[0] == '-') && (l.Length == 1 || char.IsWhiteSpace(l[1])))
				continue;
			// JS風コメント（念のため）
			if (l.TrimStart().StartsWith("//") || l.TrimStart().StartsWith("#"))
				continue;
			cleaned.Add(l);
		}
		t = string.Join("\n", cleaned).Trim();

		return t;
	}

	// 末尾カンマや制御文字を修復
	private static string RepairJson(string t)
	{
		if (string.IsNullOrWhiteSpace(t)) return t;

		// 制御文字除去（タブ/改行以外）
		t = Regex.Replace(t, @"[^\x09\x0A\x0D\x20-\x7E\u0085\u00A0-\uFFFF]", "");

		// 末尾カンマ: ,] / ,} を ] / } に直す（多段適用）
		for (int k = 0; k < 3; k++)
		{
			var fixed1 = Regex.Replace(t, @",\s*(\])", "$1");
			var fixed2 = Regex.Replace(fixed1, @",\s*(\})", "$1");
			if (fixed2 == t) break;
			t = fixed2;
		}

		// 重複カンマ ",," → "," に
		t = Regex.Replace(t, @",\s*,", ",");

		return t.Trim();
	}

	// ====== Helpers ======

	private static string ExtractJson(string s)
	{
		// まず前処理
		var t = PreSanitizeJson(s);
		if (string.IsNullOrWhiteSpace(t)) return "";

		// JSON 修復
		t = RepairJson(t);

		// もう一度 { ~ } でサンドイッチ（安全側）
		var i = t.IndexOf('{'); var j = t.LastIndexOf('}');
		if (i >= 0 && j > i) t = t.Substring(i, j - i + 1);

		return t.Trim();
	}

	private static string Clean(string code)
	{
		if (string.IsNullOrWhiteSpace(code)) return "";
		var t = code.Replace("\r\n", "\n").TrimStart('\uFEFF').Trim();
		if (t.StartsWith("```")) t = t.Trim('`');
		if (t.StartsWith("java\n", System.StringComparison.OrdinalIgnoreCase)) t = t.Substring(5);
		// 最初の package まで頭出し（安全側）
		var p = t.IndexOf("package ");
		if (p > 0) t = t.Substring(p);
		return t;
	}

	private static void EnsurePluginYml(NormalizedSpec norm, AiManifest m)
	{
		var has = m.Files.Any(f => f.Path.Replace('\\', '/').EndsWith("src/main/resources/plugin.yml"));
		if (!has)
		{
			var yml =
$@"name: {norm.PluginName}
main: {norm.PackageName}.Main
version: 1.0.0
api-version: {norm.ApiVersion}
";
			m.Files.Add(new AiFile { Path = "src/main/resources/plugin.yml", Content = yml });
		}

		var ymlFile = m.Files.FirstOrDefault(f => f.Path.Replace('\\', '/').EndsWith("src/main/resources/plugin.yml"));
		if (ymlFile != null)
		{
			var y = ymlFile.Content;
			bool hasMute = Regex.IsMatch(y, @"(?m)^\s{0,2}mute\s*:\s*$");
			bool hasUnmute = Regex.IsMatch(y, @"(?m)^\s{0,2}unmute\s*:\s*$");
			bool hasMutelist = Regex.IsMatch(y, @"(?m)^\s{0,2}mutelist\s*:\s*$|^\s{0,2}mute\s*:\s*\n.*list", RegexOptions.Singleline);

			var sb = new StringBuilder(y.TrimEnd());
			if (!hasMute)
			{
				sb.AppendLine();
				sb.AppendLine("commands:");
				sb.AppendLine("  mute:");
				sb.AppendLine("    description: Mute a player");
				sb.AppendLine("    usage: /mute <player>");
				sb.AppendLine("    permission: anyplugin.mute");
			}
			if (!hasUnmute)
			{
				if (!sb.ToString().Contains("commands:")) { sb.AppendLine("commands:"); }
				sb.AppendLine("  unmute:");
				sb.AppendLine("    description: Unmute a player");
				sb.AppendLine("    usage: /unmute <player>");
				sb.AppendLine("    permission: anyplugin.mute");
			}
			if (!hasMutelist)
			{
				if (!sb.ToString().Contains("commands:")) { sb.AppendLine("commands:"); }
				sb.AppendLine("  mutelist:");
				sb.AppendLine("    description: List muted players");
				sb.AppendLine("    usage: /mute list");
				sb.AppendLine("    permission: anyplugin.mute");
			}
			ymlFile.Content = sb.ToString();
		}
	}

	private static DesignPlan FallbackDesign(NormalizedSpec n)
	{
		var pkgPath = n.PackageName.Replace('.', '/');
		return new DesignPlan
		{
			MainClassFqn = $"{n.PackageName}.Main",
			Files = new()
			{
				new DesignFile{ Path = $"src/main/java/{pkgPath}/Main.java", Role="main" },
				new DesignFile{ Path = "src/main/resources/plugin.yml", Role="config" }
			}
		};
	}

	private static AiManifest FallbackManifest(NormalizedSpec n)
	{
		var pkg = n.PackageName; var pkgPath = pkg.Replace('.', '/');
		var main =
$@"package {pkg};

import org.bukkit.plugin.java.JavaPlugin;

public class Main extends JavaPlugin {{
    @Override public void onEnable() {{ getLogger().info(""OK_SIGNAL: "" + getName() + "" enabled""); }}
    @Override public void onDisable() {{ getLogger().info(getName() + "" disabled""); }}
}}";
		var yml =
$@"name: {n.PluginName}
main: {pkg}.Main
version: 1.0.0
api-version: {n.ApiVersion}
";
		return new AiManifest
		{
			Plugin = new PluginInfo { Name = n.PluginName, Main = $"{pkg}.Main", Version = "1.0.0", ApiVersion = n.ApiVersion },
			Files = new()
			{
				new AiFile{ Path=$"src/main/java/{pkgPath}/Main.java", Content=main },
				new AiFile{ Path="src/main/resources/plugin.yml", Content=yml }
			}
		};
	}

	private static string EnsureImports(string code)
	{
		if (string.IsNullOrWhiteSpace(code)) return code;
		if (!code.Contains("package ")) return code;

		var lines = code.Split('\n').ToList();
		int pkgIdx = lines.FindIndex(l => l.TrimStart().StartsWith("package "));
		int insertAfter = pkgIdx >= 0 ? pkgIdx + 1 : 0;

		bool hasImportsBlock = lines.Skip(insertAfter).TakeWhile(l => l.StartsWith("import ")).Any();

		// 使っている型を判定
		bool usesPlayer = Regex.IsMatch(code, @"(?<![A-Za-z0-9_])Player(?![A-Za-z0-9_])");
		bool usesListener = Regex.IsMatch(code, @"implements\s+Listener");
		bool usesEventHandler = Regex.IsMatch(code, @"@EventHandler");
		bool usesCommandExecutor = Regex.IsMatch(code, @"implements\s+CommandExecutor");
		bool usesChatEvent = Regex.IsMatch(code, @"AsyncPlayerChatEvent");

		var needed = new List<string>();
		if (usesPlayer) needed.Add("import org.bukkit.entity.Player;");
		if (usesListener) needed.Add("import org.bukkit.event.Listener;");
		if (usesEventHandler) needed.Add("import org.bukkit.event.EventHandler;");
		if (usesCommandExecutor) needed.Add("import org.bukkit.command.CommandExecutor;");
		if (usesChatEvent) needed.Add("import org.bukkit.event.player.AsyncPlayerChatEvent;");

		// 既に同じ import があるか確認
		var existing = new HashSet<string>(lines.Where(l => l.StartsWith("import ")).Select(l => l.Trim()), StringComparer.Ordinal);

		var toInsert = needed.Where(n => !existing.Contains(n)).ToList();
		if (toInsert.Count == 0) return code;

		// package の直後 or 既存 import 群の末尾に差し込む
		int lastImportIdx = lines.FindLastIndex(l => l.StartsWith("import "));
		int pos = lastImportIdx >= 0 ? lastImportIdx + 1 : insertAfter;

		lines.InsertRange(pos, toInsert);
		return string.Join("\n", lines);
	}
}
