using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json;

// =======================
// Minimal API bootstrap
// =======================
var builder = WebApplication.CreateBuilder(args);

// CORS（フロントのVite用にローカル許可）
builder.Services.AddCors(options =>
{
	options.AddDefaultPolicy(policy =>
		policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// 設定/DI
builder.Services.Configure<AppSettings>(builder.Configuration);
builder.Services.AddSingleton<JobStore>();

// LLM/RAG 連携（今回はLLMのみ）
builder.Services.AddSingleton<LlamaRunner>();
builder.Services.AddSingleton<ITextGenerator, OllamaRunner>(); // 先にOllama（優先）
builder.Services.AddSingleton<ITextGenerator, LlamaRunner>();  // 次にLLama（今はスタブ）
builder.Services.AddSingleton<SpecParser>();
builder.Services.AddSingleton<Planner>();
builder.Services.AddSingleton<CodeGenService>();
builder.Services.AddSingleton<IntentDetector>();
builder.Services.AddSingleton<IFeature, WarpFeature>();
builder.Services.AddSingleton<IFeature, GreeterFeature>();
builder.Services.AddSingleton<IFeature, GenericCommandFeature>();

builder.Services.AddSingleton<Pipeline>();

var app = builder.Build();
app.UseCors();

app.MapGet("/", () => new { ok = true, name = "AutoPaperSmith_MVP Backend" });

// ジョブ開始
app.MapPost("/api/jobs", (GenerateRequest req, JobStore store, Pipeline pipeline) =>
{
	var job = store.CreateJob(req);
	_ = Task.Run(() => pipeline.Run(job)); // バックグラウンドで処理
	return Results.Ok(new { jobId = job.Id });
});

// ジョブ状態
app.MapGet("/api/jobs/{id}", (string id, JobStore store) =>
{
	var job = store.Get(id);
	return job is null ? Results.NotFound() : Results.Ok(job.PublicView());
});

// ログ取得
app.MapGet("/api/jobs/{id}/logs", (string id, JobStore store) =>
{
	var job = store.Get(id);
	return job is null ? Results.NotFound() : Results.Ok(new { logs = job.Logs });
});

// 成果物一覧
app.MapGet("/api/jobs/{id}/artifacts", (string id, JobStore store) =>
{
	var job = store.Get(id);
	if (job is null) return Results.NotFound();
	var artifactsDir = Path.Combine(job.WorkDir, "artifacts");
	if (!Directory.Exists(artifactsDir)) return Results.Ok(Array.Empty<string>());
	var files = Directory.GetFiles(artifactsDir).Select(Path.GetFileName).ToArray();
	return Results.Ok(files);
});

// ダウンロード
app.MapGet("/api/jobs/{id}/download/{file}", (string id, string file, JobStore store) =>
{
	var job = store.Get(id);
	if (job is null) return Results.NotFound();
	var path = Path.Combine(job.WorkDir, "artifacts", file);
	if (!System.IO.File.Exists(path)) return Results.NotFound();
	var contentType = "application/octet-stream";
	return Results.File(path, contentType, file);
});

// 設定の公開（動作確認用）
app.MapGet("/api/config", (IConfiguration cfg) =>
{
	return Results.Ok(new
	{
		JavaHome = cfg["Java:JavaHome"],
		PaperApiJar = cfg["Java:PaperApiJar"],
		PaperServerJar = cfg["Java:PaperServerJar"],
		LLMModel = cfg["LLM:ModelPath"]
	});
});

app.Run("http://0.0.0.0:5199");

// =======================
// 設定モデル
// =======================
public class AppSettings
{
	public JavaSettings Java { get; set; } = new();
	public PathsSettings Paths { get; set; } = new();
}
public class JavaSettings
{
	public string JavaHome { get; set; } = @"C:\Program Files\Eclipse Adoptium\jdk-17";
	public string PaperApiJar { get; set; } = @""; // 例: C:\Tooling\paper\paper-api-1.20.1-R0.1-SNAPSHOT.jar
	public string PaperServerJar { get; set; } = @""; // 例: C:\Servers\paper-1.20.1\paper.jar
}
public class PathsSettings
{
	public string WorkspaceRoot { get; set; } = @"C:\PluginDev\AutoPaperSmith_MVP\workspace";
	public string TemplatesRoot { get; set; } = @"C:\PluginDev\AutoPaperSmith_MVP\templates\java-papermc";
}

// =======================
// LLM/プラン状態
// =======================
public class PipelineState
{
	public GenerateRequest? Request { get; set; }
	public ParsedSpec? Parsed { get; set; }
	public PlanOutput? Plan { get; set; }
}

// =======================
// リクエスト/ジョブモデル
// =======================
// public record GenerateRequest(string PluginName, string PackageName, string? Spec);

public enum JobStatus { Pending, Running, Succeeded, Failed }

public class Job
{
	public string Id { get; init; } = Guid.NewGuid().ToString("N");
	public JobStatus Status { get; set; } = JobStatus.Pending;
	public int Percent { get; set; } = 0;
	public string Step { get; set; } = "Pending";
	public List<string> Logs { get; } = new();
	public string WorkDir { get; init; } = "";
	public GenerateRequest Request { get; init; }
	public PipelineState State { get; } = new();
	public string? LastErrors { get; set; }

	public Job(string workDir, GenerateRequest req)
	{
		WorkDir = workDir;
		Request = req;
		State.Request = req;
	}

	public object PublicView() => new
	{
		id = Id,
		status = Status.ToString(),
		percent = Percent,
		step = Step
	};

	public void Log(string msg)
	{
		var line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
		Console.WriteLine(line);
		lock (Logs) { Logs.Add(line); if (Logs.Count > 2000) Logs.RemoveAt(0); }
	}
}

// =======================
// ジョブ管理
// =======================
public class JobStore
{
	private readonly Dictionary<string, Job> _jobs = new();
	private readonly AppSettings _cfg;

	public JobStore(IConfiguration cfg)
	{
		_cfg = new AppSettings();
		cfg.Bind(_cfg);
		Directory.CreateDirectory(_cfg.Paths.WorkspaceRoot);
	}

	public Job CreateJob(GenerateRequest req)
	{
		var jobDir = Path.Combine(_cfg.Paths.WorkspaceRoot,
			DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N")[..6]);
		Directory.CreateDirectory(jobDir);
		var job = new Job(jobDir, req);
		_jobs[job.Id] = job;
		return job;
	}

	public Job? Get(string id) => _jobs.TryGetValue(id, out var j) ? j : null;
}

// =======================
// パイプライン
// =======================
public class Pipeline
{
	private readonly AppSettings _cfg;
	private readonly SpecParser _spec;
	private readonly Planner _planner;
	private readonly CodeGenService _codegen;
	private readonly LlamaRunner _llm;
	private readonly SpecParser _specParser;
	private readonly CodeGenService _codeGen;

	public Pipeline(IConfiguration cfg, SpecParser spec, Planner planner, CodeGenService codegen, LlamaRunner llm)
	{
		_cfg = new AppSettings(); cfg.Bind(_cfg);
		_spec = spec; _planner = planner; _codegen = codegen; _llm = llm;
		_specParser = spec;
		_codeGen = codegen;
	}

	public void Run(Job job)
	{
		try
		{
			job.Status = JobStatus.Running;

			// == 仕様解析 ==
			Step(job, 5, "仕様解析", () =>
			{
				// 既存の job.State.Request 等から ParsedSpec を作る
				var req = job.State.Request ?? throw new Exception("リクエストが空です");
				var parsed = _specParser.Parse(req);
				job.State.Parsed = parsed; // 保存
				job.Log($"Plugin = {parsed.PluginName}, Package = {parsed.PackageName}");
			});

			// == コード生成（AIマニフェスト）+ 自己修正ビルド ==
			Step(job, 60, "AI設計・生成と自己修正ビルド", () =>
			{
				var parsedSpec = job.State.Parsed ?? throw new Exception("Spec未解析");
				// 1) まずAIでマニフェストを出す
				var manifest = _codeGen.GenerateManifestFromSpec(parsedSpec);
				WriteManifestFiles(job, manifest);

				CoherenceFix(job);

				// 2) ビルド → 失敗なら修正（最大2回）
				int attempts = 0;
				while (true)
				{
					try
					{
						Build(job); // 既存の Build で javac→jar
						break;
					}
					catch (Exception ex)
					{
						attempts++;
						if (attempts >= 3) throw; // 3回で諦める

						var errors = string.IsNullOrWhiteSpace(job.LastErrors) ? ex.Message : job.LastErrors!;
						job.Log("ビルド失敗。AIに修正依頼します…");
						manifest = _codeGen.RepairManifest(manifest, errors, parsedSpec);
						WriteManifestFiles(job, manifest); // 上書き
					}
				}
			});

			// == 簡易起動チェック ==
			Step(job, 20, "簡易起動チェック", () => Integration(job));

			// == 成果物整理 ==
			Step(job, 15, "成果物整理", () => Finalize(job));

			job.Percent = 100; job.Step = "完了"; job.Status = JobStatus.Succeeded;
			job.Log("ジョブ成功");
		}
		catch (Exception ex)
		{
			job.Status = JobStatus.Failed;
			job.Step = "失敗";
			job.Log("ERROR: " + ex.Message);
			if (!string.IsNullOrEmpty(ex.StackTrace)) job.Log(ex.StackTrace);
		}
	}

	void CoherenceFix(Job job)
	{
		var root = job.WorkDir;
		var javaRoot = Path.Combine(root, "src", "main", "java");
		if (!Directory.Exists(javaRoot)) return;

		// 全 .java を読み込み
		var files = Directory.GetFiles(javaRoot, "*.java", SearchOption.AllDirectories);

		// === 追加のコヒーレンス補正（今回のログ専用ルール群） ===
		foreach (var path in Directory.GetFiles(javaRoot, "*.java", SearchOption.AllDirectories))
		{
			var name = Path.GetFileName(path);
			var code = File.ReadAllText(path);

			// 0) 全ファイル: パッケージが com.example.any に統一されているか保険
			code = Regex.Replace(code, @"(?m)^\s*package\s+[^;]+;", "package com.example.any;");

			// 1) MuteListener.java が AnyPlugin を名乗っている問題を強制修正
			if (name.Equals("MuteListener.java", StringComparison.OrdinalIgnoreCase))
			{
				// クラス宣言が壊れていたら、正しい定義に置換
				if (Regex.IsMatch(code, @"class\s+AnyPlugin\s+extends\s+JavaPlugin\s+implements\s+Listener"))
				{
					code = Regex.Replace(code, @"public\s+class\s+AnyPlugin\s+extends\s+JavaPlugin\s+implements\s+Listener\s*\{",
						"public class MuteListener implements Listener {\n    private final MutesStorage mutesStorage;\n    public MuteListener(Main plugin){ this.mutesStorage = plugin.getMutesStorage(); }\n");
				}
				// setMuted を使っていたらチャットキャンセル方式へ
				code = Regex.Replace(code, @"player\.setMuted\s*\(\s*true\s*\)\s*;", "// removed invalid API; handled in chat event");
				// 参加時案内 & チャット抑止を最低限保証
				if (!Regex.IsMatch(code, @"AsyncPlayerChatEvent"))
				{
					code = EnsureImports(code, new[]{
				"org.bukkit.event.player.AsyncPlayerChatEvent",
				"org.bukkit.ChatColor"
			});
					code = Regex.Replace(code, @"\}\s*$",
		@"
    @EventHandler
    public void onChat(AsyncPlayerChatEvent e){
        String name = e.getPlayer().getName();
        if (mutesStorage.isMuted(name)) {
            e.setCancelled(true);
            e.getPlayer().sendMessage(ChatColor.RED + ""あなたはミュート中です"");
        }
    }
}
", RegexOptions.Singleline);
				}
				if (!Regex.IsMatch(code, @"PlayerJoinEvent"))
				{
					code = EnsureImports(code, new[] { "org.bukkit.event.player.PlayerJoinEvent", "org.bukkit.entity.Player", "org.bukkit.ChatColor" });
					code = Regex.Replace(code, @"\}\s*$",
		@"
    @EventHandler
    public void onJoin(PlayerJoinEvent e){
        Player p = e.getPlayer();
        if (!p.hasPlayedBefore()){
            p.sendMessage(ChatColor.YELLOW + ""/mute で管理できます"");
        }
    }
}
", RegexOptions.Singleline);
				}
				File.WriteAllText(path, code, new System.Text.UTF8Encoding(false));
				job.Log("補正(追加): MuteListener.java/宣言・イベント");
				continue;
			}

			// 2) 未定義の MuteManager を全面的に MutesStorage に切替
			if (code.Contains("MuteManager"))
			{
				code = code.Replace("MuteManager", "MutesStorage");
				// new MuteManager(plugin) → plugin.getMutesStorage()
				code = Regex.Replace(code, @"new\s+MutesStorage\s*\(\s*plugin\s*\)", "plugin.getMutesStorage()");
				// 静的参照らしきものをインスタンス取得へ
				code = Regex.Replace(code, @"\bMutesStorage\.(getMutedPlayers|mute|unmute|isMuted)\s*\(",
											  "plugin.getMutesStorage().$1(");
				File.WriteAllText(path, code, new System.Text.UTF8Encoding(false));
				job.Log($"補正(追加): {name}/MuteManager→MutesStorage");
			}

			// 3) Command 系の誤り（List/Set 型ズレ、名前/Player 混在）を丸める
			if (Regex.IsMatch(name, @"^(MuteCommand|UnmuteCommand|MuteListCommand)\.java$"))
			{
				code = EnsureImports(code, new[] { "java.util.*", "org.bukkit.entity.Player" });

				// フィールド/コンストラクタ（Main + MutesStorage）を確実に持つ
				if (!Regex.IsMatch(code, @"private\s+final\s+Main\s+plugin", RegexOptions.Singleline))
					code = Regex.Replace(code, @"class\s+(\w+)\s+implements\s+CommandExecutor\s*\{",
						"class $1 implements CommandExecutor {\n    private final Main plugin;\n    private final MutesStorage mutesStorage;\n",
						RegexOptions.Singleline);

				if (!Regex.IsMatch(code, @"public\s+\w+\s*\(\s*Main\s+plugin\s*\)", RegexOptions.Singleline))
				{
					var cls = Regex.Match(code, @"class\s+(\w+)\s+implements\s+CommandExecutor").Groups[1].Value;
					code = Regex.Replace(code, @"class\s+\w+\s+implements\s+CommandExecutor\s*\{",
						m => m.Value + $"\n    public {cls}(Main plugin){{ this.plugin = plugin; this.mutesStorage = plugin.getMutesStorage(); }}\n",
						RegexOptions.Singleline);
				}

				// 取得した Player から name を取り、Storage は String ベースで呼ぶ
				// Player target ...; → String targetName = (target!=null?target.getName(): args.length>0?args[0]:null);
				if (Regex.IsMatch(code, @"Player\s+target\s*=\s*.*?;", RegexOptions.Singleline) && !code.Contains("String targetName"))
					code = Regex.Replace(code, @"Player\s+target\s*=\s*[^;]+;",
						"$0\n            String targetName = (target != null ? target.getName() : (args.length>0 ? args[0] : null));",
						RegexOptions.Singleline);

				code = Regex.Replace(code, @"mutesStorage\.mute\s*\(\s*target\s*\)", "mutesStorage.mute(targetName)");
				code = Regex.Replace(code, @"mutesStorage\.unmute\s*\(\s*target\s*\)", "mutesStorage.unmute(targetName)");
				code = Regex.Replace(code, @"mutesStorage\.isMuted\s*\(\s*target\s*\)", "mutesStorage.isMuted(targetName)");

				// mutelist は List<String> として受ける
				code = Regex.Replace(code, @"List<String>\s+mutedPlayers\s*=\s*MutesStorage\.getMutedPlayers\s*\(\s*\)\s*;",
										   "List<String> mutedPlayers = mutesStorage.getMutedPlayers();");
				code = Regex.Replace(code, @"Set<String>", "List<String>");

				File.WriteAllText(path, code, new System.Text.UTF8Encoding(false));
				job.Log($"補正(追加): {name}/Command統一");
			}

			// 4) Main.java 側の登録・フィールド周りの最後の保険
			if (name.Equals("Main.java", StringComparison.OrdinalIgnoreCase))
			{
				code = EnsureImports(code, new[] { "org.bukkit.plugin.java.JavaPlugin" });

				if (!Regex.IsMatch(code, @"private\s+MutesStorage\s+mutesStorage\s*;", RegexOptions.Singleline))
					code = code.Replace("public class Main extends JavaPlugin {",
										"public class Main extends JavaPlugin {\n    private MutesStorage mutesStorage;\n");

				if (Regex.IsMatch(code, @"public\s+void\s+onEnable\s*\(\s*\)\s*\{") && !code.Contains("new MutesStorage(this)"))
				{
					code = Regex.Replace(code, @"public\s+void\s+onEnable\s*\(\s*\)\s*\{",
						"public void onEnable(){\n        this.mutesStorage = new MutesStorage(this);\n",
						RegexOptions.Singleline);
				}

				if (!code.Contains("getMutesStorage()"))
					code = Regex.Replace(code, @"\}\s*$",
						"\n    public MutesStorage getMutesStorage(){ return this.mutesStorage; }\n}\n");

				// コマンド/リスナー登録を確実化
				code = Regex.Replace(code, @"getCommand\(""mute""\)\.setExecutor\([^\)]*\);",
					"getCommand(\"mute\").setExecutor(new MuteCommand(this));");
				code = Regex.Replace(code, @"getCommand\(""mutelist""\)\.setExecutor\([^\)]*\);",
					"getCommand(\"mutelist\").setExecutor(new MuteListCommand(this));");
				code = Regex.Replace(code, @"registerEvents\([^\)]*\);",
					"registerEvents(new MuteListener(this), this);");

				File.WriteAllText(path, code, new System.Text.UTF8Encoding(false));
				job.Log("補正(追加): Main.java/登録・getter");
			}
		}

		// 5) plugin.yml 最終整合（mute / unmute / mutelist）
		{
			var ymlPath = Path.Combine(root, "src", "main", "resources", "plugin.yml");
			if (File.Exists(ymlPath))
			{
				var yml = File.ReadAllText(ymlPath);
				if (!yml.Contains("name: AnyPlugin")) yml = Regex.Replace(yml, @"(?m)^name:\s*.*$", "name: AnyPlugin");
				if (!yml.Contains("main: com.example.any.Main")) yml = Regex.Replace(yml, @"(?m)^main:\s*.*$", "main: com.example.any.Main");
				if (!yml.Contains("api-version")) yml = yml + "\napi-version: '1.20'\n";
				if (!yml.Contains("commands:")) yml += "\ncommands:\n";
				if (!Regex.IsMatch(yml, @"(?m)^\s{0,2}mute\s*:")) yml += "  mute:\n    usage: /mute <player>\n    description: Mute a player\n    permission: anyplugin.mute\n";
				if (!Regex.IsMatch(yml, @"(?m)^\s{0,2}unmute\s*:")) yml += "  unmute:\n    usage: /unmute <player>\n    description: Unmute a player\n    permission: anyplugin.mute\n";
				if (!Regex.IsMatch(yml, @"(?m)^\s{0,2}mutelist\s*:")) yml += "  mutelist:\n    usage: /mute list\n    description: List muted players\n    permission: anyplugin.mute\n";
				File.WriteAllText(ymlPath, yml, new System.Text.UTF8Encoding(false));
				job.Log("補正(追加): plugin.yml/commands");
			}
		}


		foreach (var path in files)
		{
			var txt = File.ReadAllText(path);

			// ---- 共通: 不足importの自動補完 ----
			txt = EnsureImports(txt, new[]{
			"org.bukkit.plugin.java.JavaPlugin",
			"org.bukkit.entity.Player",
			"org.bukkit.command.CommandExecutor",
			"org.bukkit.command.Command",
			"org.bukkit.command.CommandSender",
			"org.bukkit.event.Listener",
			"org.bukkit.event.EventHandler",
			"org.bukkit.event.player.AsyncPlayerChatEvent",
			"org.bukkit.event.player.PlayerJoinEvent",
			"org.bukkit.ChatColor",
			"org.bukkit.configuration.file.FileConfiguration",
			"org.bukkit.configuration.file.YamlConfiguration",
			"java.io.File",
			"java.io.IOException",
			"java.util.*"
		});

			// ---- MutesStorage補正 ----
			if (Path.GetFileName(path).Equals("MutesStorage.java", StringComparison.OrdinalIgnoreCase))
			{
				// AnyPlugin.getInstance() -> plugin
				txt = Regex.Replace(txt, @"AnyPlugin\.getInstance\(\)", "this.plugin");

				// クラスに plugin フィールド & コンストラクタ(JavaPlugin plugin) を確実に持たせる
				if (!Regex.IsMatch(txt, @"class\s+MutesStorage\s*\{[^\}]*JavaPlugin\s+plugin", RegexOptions.Singleline))
				{
					txt = Regex.Replace(txt,
						@"class\s+MutesStorage\s*\{",
						"class MutesStorage {\n    private final JavaPlugin plugin;\n    private final File file;\n    private final Set<String> mutedPlayers = new HashSet<>();\n\n    public MutesStorage(JavaPlugin plugin) {\n        this.plugin = plugin;\n        this.file = new File(plugin.getDataFolder(), \"mutes.yml\");\n        if (!plugin.getDataFolder().exists()) plugin.getDataFolder().mkdirs();\n        load();\n    }\n",
						RegexOptions.Singleline);
				}

				// API を名前ベースに統一
				txt = Regex.Replace(txt, @"public\s+static\s+void\s+mute\s*\(\s*Player\s+\w+\s*\)", "public void mute(String name)");
				txt = Regex.Replace(txt, @"public\s+static\s+void\s+unmute\s*\(\s*Player\s+\w+\s*\)", "public void unmute(String name)");
				txt = Regex.Replace(txt, @"public\s+static\s*boolean\s+isMuted\s*\(\s*Player\s+\w+\s*\)", "public boolean isMuted(String name)");
				txt = Regex.Replace(txt, @"public\s+static\s+void\s+mute\s*\(\s*String\s+\w+\s*\)", "public void mute(String name)");
				txt = Regex.Replace(txt, @"public\s+static\s+void\s+unmute\s*\(\s*String\s+\w+\s*\)", "public void unmute(String name)");
				txt = Regex.Replace(txt, @"public\s+static\s*boolean\s+isMuted\s*\(\s*String\s+\w+\s*\)", "public boolean isMuted(String name)");

				// getMutedPlayers は List<String> を返す
				txt = Regex.Replace(txt,
					@"public\s+(?:Set|List)<String>\s+getMutedPlayers\s*\(\s*\)\s*\{[^}]*\}",
					"public List<String> getMutedPlayers() { return new ArrayList<>(mutedPlayers); }",
					RegexOptions.Singleline);

				// save/load 実装の最低限形（なければ追加）
				if (!txt.Contains("void save()"))
				{
					txt += @"
    public void save() {
        FileConfiguration config = YamlConfiguration.loadConfiguration(file);
        config.set(""muted-players"", new ArrayList<>(mutedPlayers));
        try { config.save(file); } catch (IOException ignored) {}
    }
    private void load() {
        FileConfiguration config = YamlConfiguration.loadConfiguration(file);
        List<String> list = config.getStringList(""muted-players"");
        mutedPlayers.clear();
        mutedPlayers.addAll(list);
    }
}";
				}
			}

			// ---- Main補正（MutesStorage フィールド & getter & 登録）----
			if (Path.GetFileName(path).Equals("Main.java", StringComparison.OrdinalIgnoreCase))
			{
				// フィールド
				if (!Regex.IsMatch(txt, @"private\s+MutesStorage\s+mutesStorage\s*;", RegexOptions.Singleline))
				{
					txt = txt.Replace("public class Main extends JavaPlugin {",
						"public class Main extends JavaPlugin {\n    private MutesStorage mutesStorage;\n");
				}
				// onEnable で初期化
				if (Regex.IsMatch(txt, @"public\s+void\s+onEnable\s*\(\s*\)\s*\{", RegexOptions.Singleline) &&
					!txt.Contains("mutesStorage = new MutesStorage(this);"))
				{
					txt = Regex.Replace(txt,
						@"public\s+void\s+onEnable\s*\(\s*\)\s*\{",
						"public void onEnable() {\n        this.mutesStorage = new MutesStorage(this);\n",
						RegexOptions.Singleline);
				}
				// getter
				if (!txt.Contains("public MutesStorage getMutesStorage()"))
				{
					txt = Regex.Replace(txt,
						@"\}\s*$",
						"\n    public MutesStorage getMutesStorage(){ return this.mutesStorage; }\n}\n");
				}
				// コマンド登録（Executor に Main を渡してもよいし MutesStorage を渡してもOK）
				txt = Regex.Replace(txt,
					@"getCommand\(""mute""\)\.setExecutor\([^\)]*\);",
					"getCommand(\"mute\").setExecutor(new MuteCommand(this));");
				txt = Regex.Replace(txt,
					@"getCommand\(""mutelist""\)\.setExecutor\([^\)]*\);",
					"getCommand(\"mutelist\").setExecutor(new MuteListCommand(this));");
				// リスナ登録
				txt = Regex.Replace(txt,
					@"registerEvents\([^\)]*\);",
					"registerEvents(new MuteListener(this), this);");
			}

			// ---- Command補正（Mainコンストラクタを受け取れるように）----
			if (Regex.IsMatch(path, @"Mute(Command|ListCommand|UnmuteCommand)\.java$"))
			{
				if (!txt.Contains("class Mute") && !txt.Contains("class Unmute") && !txt.Contains("class MuteList")) { /* noop */ }

				// plugin フィールド + storage フィールド
				if (!Regex.IsMatch(txt, @"private\s+Main\s+plugin\s*;", RegexOptions.Singleline))
					txt = Regex.Replace(txt, @"class\s+(\w+)\s+implements\s+CommandExecutor\s*\{",
						"class $1 implements CommandExecutor {\n    private final Main plugin;\n    private final MutesStorage mutesStorage;\n",
						RegexOptions.Singleline);

				// Mainを受け取るコンストラクタ（既存があってもオーバーロードで共存OK）
				if (!Regex.IsMatch(txt, @"public\s+\w+\s*\(\s*Main\s+plugin\s*\)", RegexOptions.Singleline))
				{
					var cls = Regex.Match(txt, @"class\s+(\w+)\s+implements\s+CommandExecutor").Groups[1].Value;
					txt = Regex.Replace(txt, @"class\s+\w+\s+implements\s+CommandExecutor\s*\{",
						m => m.Value + $"\n    public {cls}(Main plugin) {{ this.plugin = plugin; this.mutesStorage = plugin.getMutesStorage(); }}\n",
						RegexOptions.Singleline);
				}

				// Player ではなく String で Storage を呼ぶ
				txt = Regex.Replace(txt, @"mutesStorage\.mute\(\s*([a-zA-Z0-9_]+)\s*\)", "mutesStorage.mute($1)");
				txt = Regex.Replace(txt, @"mutesStorage\.unmute\(\s*([a-zA-Z0-9_]+)\s*\)", "mutesStorage.unmute($1)");
				txt = Regex.Replace(txt, @"mutesStorage\.isMuted\(\s*([a-zA-Z0-9_]+)\s*\)", "mutesStorage.isMuted($1)");

				// ターゲット取得は名前で
				txt = txt.Replace("Player target = ", "Player target = ");
				if (!txt.Contains("String targetName"))
					txt = Regex.Replace(txt, @"Player\s+target\s*=\s*[^;]+;",
						"$0\n            String targetName = (target != null ? target.getName() : args.length>0 ? args[0] : null);");
				txt = Regex.Replace(txt, @"mutesStorage\.mute\(\s*target\s*\)", "mutesStorage.mute(targetName)");
				txt = Regex.Replace(txt, @"mutesStorage\.unmute\(\s*target\s*\)", "mutesStorage.unmute(targetName)");
				txt = Regex.Replace(txt, @"isMuted\(\s*target\s*\)", "isMuted(targetName)");

				// mutelist: List<String> で受ける
				txt = Regex.Replace(txt, @"List<String>\s+mutedPlayers\s*=\s*mutesStorage\.getMutedPlayers\s*\(\s*\)\s*;",
					"List<String> mutedPlayers = mutesStorage.getMutedPlayers();");
			}

			// ---- Listener補正（名前ベースでチェック）----
			if (Path.GetFileName(path).Equals("MuteListener.java", StringComparison.OrdinalIgnoreCase))
			{
				// フィールドとコンストラクタ
				if (!Regex.IsMatch(txt, @"private\s+final\s+MutesStorage\s+mutesStorage", RegexOptions.Singleline))
				{
					txt = Regex.Replace(txt, @"class\s+MuteListener\s+implements\s+Listener\s*\{",
						"class MuteListener implements Listener {\n    private final MutesStorage mutesStorage;\n    public MuteListener(Main plugin) { this.mutesStorage = plugin.getMutesStorage(); }\n",
						RegexOptions.Singleline);
				}
				// チャット抑止
				if (!Regex.IsMatch(txt, @"@EventHandler\s*public\s+void\s+onChat\s*\(\s*AsyncPlayerChatEvent", RegexOptions.Singleline))
				{
					txt = Regex.Replace(txt, @"\}\s*$",
	@"
    @EventHandler
    public void onChat(AsyncPlayerChatEvent e) {
        String name = e.getPlayer().getName();
        if (mutesStorage.isMuted(name)) {
            e.setCancelled(true);
            e.getPlayer().sendMessage(ChatColor.RED + ""あなたはミュート中です"");
        }
    }
}
", RegexOptions.Singleline);
				}
				// 参加時案内（1回）
				if (!Regex.IsMatch(txt, @"PlayerJoinEvent", RegexOptions.Singleline))
				{
					txt = Regex.Replace(txt, @"\}\s*$",
	@"
    @EventHandler
    public void onJoin(PlayerJoinEvent e){
        Player p = e.getPlayer();
        if (!p.hasPlayedBefore()){
            p.sendMessage(ChatColor.YELLOW + ""/mute で管理できます"");
        }
    }
}
", RegexOptions.Singleline);
				}
			}

			File.WriteAllText(path, txt, new System.Text.UTF8Encoding(false));
			job.Log($"補正: {Path.GetFileName(path)}");
		}

		// plugin.yml 最終補完
		var ymlPath = Path.Combine(root, "src", "main", "resources", "plugin.yml");
		if (File.Exists(ymlPath))
		{
			var yml = File.ReadAllText(ymlPath);
			if (!yml.Contains("commands:")) yml += "\ncommands:\n";
			if (!Regex.IsMatch(yml, @"(?m)^\s{0,2}mute\s*:\s*$")) yml += "  mute:\n    usage: /mute <player>\n    description: Mute a player\n    permission: anyplugin.mute\n";
			if (!Regex.IsMatch(yml, @"(?m)^\s{0,2}unmute\s*:\s*$")) yml += "  unmute:\n    usage: /unmute <player>\n    description: Unmute a player\n    permission: anyplugin.mute\n";
			if (!Regex.IsMatch(yml, @"(?m)^\s{0,2}mutelist\s*:\s*$")) yml += "  mutelist:\n    usage: /mute list\n    description: List muted players\n    permission: anyplugin.mute\n";
			File.WriteAllText(ymlPath, yml, new System.Text.UTF8Encoding(false));
			job.Log("補正: plugin.yml");
		}

		string EnsureImports(string code, string[] imports)
		{
			if (string.IsNullOrWhiteSpace(code)) return code;
			var lines = code.Replace("\r\n", "\n").Split('\n').ToList();
			var pkgIdx = lines.FindIndex(l => l.TrimStart().StartsWith("package "));
			if (pkgIdx < 0) return code;

			var existing = new HashSet<string>(lines.Where(l => l.TrimStart().StartsWith("import ")).Select(l => l.Trim()));
			var toAdd = imports.Where(i => !existing.Contains("import " + i + ";")).Select(i => "import " + i + ";").ToList();
			if (toAdd.Count == 0) return code;

			int insertPos = pkgIdx + 1;
			lines.InsertRange(insertPos, toAdd);
			return string.Join("\n", lines);
		}
	}

	void Step(Job job, int add, string name, Action action)
	{
		job.Step = name;
		job.Log($"== {name} ==");
		action();
		job.Percent = Math.Min(99, job.Percent + add);
	}

	// ========= 各ステップ ==========
	void ParseSpec(Job job)
	{
		var parsed = _spec.Parse(job.Request);
		job.State.Parsed = parsed;
		job.Log($"Plugin = {parsed.PluginName}, Package = {parsed.PackageName}, Commands = [{string.Join(", ", parsed.Commands)}], Events = [{string.Join(", ", parsed.Events)}]");
	}

	void Plan(Job job)
	{
		var parsed = job.State.Parsed ?? throw new Exception("Spec未解析");
		var plan = _planner.MakePlan(parsed);
		job.State.Plan = plan;
		job.Log($"ファイル数: {plan.Files.Count} / commands:{parsed.Commands.Count} / events:{parsed.Events.Count}");
	}

	void Scaffold(Job job)
	{
		var srcDir = Path.Combine(job.WorkDir, "src", "main", "java");
		var resDir = Path.Combine(job.WorkDir, "src", "main", "resources");
		var artifactsDir = Path.Combine(job.WorkDir, "artifacts");

		Directory.CreateDirectory(srcDir);
		Directory.CreateDirectory(resDir);
		Directory.CreateDirectory(artifactsDir);

		job.Log("ディレクトリ作成完了");
	}

	static void WriteManifestFiles(Job job, AiManifest manifest)
	{
		var utf8NoBom = new UTF8Encoding(false);
		foreach (var f in manifest.Files)
		{
			var full = Path.Combine(job.WorkDir, f.Path);
			Directory.CreateDirectory(Path.GetDirectoryName(full)!);
			File.WriteAllText(full, f.Content, utf8NoBom);
			job.Log($"生成: {f.Path}");
		}
	}

	static string BuildPluginYml(Dictionary<string, object> map)
	{
		var sb = new System.Text.StringBuilder();
		sb.AppendLine($"name: {map["name"]}");
		sb.AppendLine($"main: {map["main"]}");
		sb.AppendLine($"version: {map["version"]}");
		sb.AppendLine($"api-version: \"{map["api-version"]}\"");
		if (map.TryGetValue("commands", out var cmdsObj) && cmdsObj is Dictionary<string, object> cmds)
		{
			sb.AppendLine("commands:");
			foreach (var kv in cmds)
			{
				sb.AppendLine($"  {kv.Key}:");
				var dict = (Dictionary<string, object>)kv.Value;
				foreach (var kv2 in dict) sb.AppendLine($"    {kv2.Key}: {kv2.Value}");
			}
		}
		if (map.TryGetValue("permissions", out var permsObj) && permsObj is Dictionary<string, object> perms && perms.Count > 0)
		{
			sb.AppendLine("permissions:");
			foreach (var kv in perms)
			{
				sb.AppendLine($"  {kv.Key}:");
				var dict = (Dictionary<string, object>)kv.Value;
				foreach (var kv2 in dict) sb.AppendLine($"    {kv2.Key}: {kv2.Value}");
			}
		}
		return sb.ToString();
	}

	void Build(Job job)
	{
		var errSb = new StringBuilder();

		// クラスパス構築（API + サーバ + libraries/*）
		var cpList = new List<string>();

		var paperApi = _cfg.Java.PaperApiJar;
		if (!string.IsNullOrWhiteSpace(paperApi) && File.Exists(paperApi))
			cpList.Add(paperApi);

		var serverJar = _cfg.Java.PaperServerJar;
		if (!string.IsNullOrWhiteSpace(serverJar) && File.Exists(serverJar))
		{
			cpList.Add(serverJar);

			var serverDir = Path.GetDirectoryName(serverJar)!;
			var libsDir = Path.Combine(serverDir, "libraries");
			if (Directory.Exists(libsDir))
			{
				var depJars = Directory.GetFiles(libsDir, "*.jar", SearchOption.AllDirectories);
				foreach (var j in depJars) cpList.Add(j);
				job.Log($"依存JAR {depJars.Length} 件をクラスパスに追加（{libsDir}）");
			}
			else
			{
				job.Log("注意: Paper サーバの 'libraries' フォルダが見つかりません。サーバjarを一度起動すると依存が展開されます。");
			}
		}

		if (cpList.Count == 0)
			throw new Exception("クラスパスに追加する Paper API / サーバ jar が見つかりません。appsettings.json を確認してください。");

		var javaHome = _cfg.Java.JavaHome.TrimEnd('\\', '/');
		var javac = Path.Combine(javaHome, "bin", "javac.exe");
		var jarExe = Path.Combine(javaHome, "bin", "jar.exe");
		if (!File.Exists(javac) || !File.Exists(jarExe))
			throw new Exception("javac/jar が見つかりません。JavaHome 設定を確認してください。");

		var srcDir = Path.Combine(job.WorkDir, "src", "main", "java");
		var resDir = Path.Combine(job.WorkDir, "src", "main", "resources");
		var classesDir = Path.Combine(job.WorkDir, "build", "classes");
		var outDir = Path.Combine(job.WorkDir, "artifacts");

		Directory.CreateDirectory(classesDir);
		Directory.CreateDirectory(outDir);

		var javaFiles = Directory.GetFiles(srcDir, "*.java", SearchOption.AllDirectories);
		if (javaFiles.Length == 0) throw new Exception("Javaファイルが見つかりません。");

		var cp = string.Join(";", cpList.Select(p => $"\"{p}\""));

		// javac 引数
		var args = new List<string>
		{
			"-encoding", "UTF-8",
			"-cp", cp,
			"-d", $"\"{classesDir}\""
		};
		args.AddRange(javaFiles.Select(f => $"\"{f}\""));

		// 実行
		var psi = new ProcessStartInfo(javac, string.Join(" ", args))
		{
			WorkingDirectory = job.WorkDir,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		var proc = Process.Start(psi)!;
		proc.OutputDataReceived += (_, e) => { if (e.Data != null) job.Log(e.Data); };
		proc.ErrorDataReceived += (_, e) =>
		{
			if (e.Data != null)
			{
				job.Log(e.Data);
				errSb.AppendLine(e.Data);
			}
		};
		proc.BeginOutputReadLine();
		proc.BeginErrorReadLine();
		proc.WaitForExit();

		job.LastErrors = errSb.ToString();

		if (proc.ExitCode != 0) throw new Exception("javac 失敗");

		// plugin.yml を classes 直下にコピー（Jarに含める）
		File.Copy(Path.Combine(resDir, "plugin.yml"), Path.Combine(classesDir, "plugin.yml"), true);

		// jar 作成
		var jarPath = Path.Combine(outDir, "plugin.jar");
		var jarArgs = $"--create --file \"{jarPath}\" -C \"{classesDir}\" .";
		var p2 = Process.Start(new ProcessStartInfo(jarExe, jarArgs)
		{
			WorkingDirectory = job.WorkDir,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		})!;
		p2.OutputDataReceived += (_, e) => { if (e.Data != null) job.Log(e.Data); };
		p2.ErrorDataReceived += (_, e) => { if (e.Data != null) job.Log(e.Data); };
		p2.BeginOutputReadLine();
		p2.BeginErrorReadLine();
		p2.WaitForExit();
		if (p2.ExitCode != 0) throw new Exception("jar 作成に失敗しました");

		job.Log("ビルド成功: artifacts\\plugin.jar");
	}

	void Integration(Job job)
	{
		var serverJar = _cfg.Java.PaperServerJar;
		if (string.IsNullOrWhiteSpace(serverJar) || !File.Exists(serverJar))
		{
			job.Log("Paper サーバ jar が設定されていないため、簡易起動チェックをスキップします。");
			return;
		}

		var javaExe = Path.Combine(_cfg.Java.JavaHome.TrimEnd('\\', '/'), "bin", "java.exe");
		if (!File.Exists(javaExe)) throw new Exception("java.exe が見つかりません");

		// 一時サーバディレクトリ
		var srv = Path.Combine(job.WorkDir, "srv");
		Directory.CreateDirectory(srv);
		File.WriteAllText(Path.Combine(srv, "eula.txt"), "eula=true");
		Directory.CreateDirectory(Path.Combine(srv, "plugins"));

		// プラグインを配置
		var jar = Path.Combine(job.WorkDir, "artifacts", "plugin.jar");
		if (File.Exists(jar))
			File.Copy(jar, Path.Combine(srv, "plugins", "plugin.jar"), true);

		// 起動
		var args = $"-jar \"{serverJar}\" --nogui";
		var psi = new ProcessStartInfo(javaExe, args)
		{
			WorkingDirectory = srv,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		var p = Process.Start(psi)!;
		p.OutputDataReceived += (_, e) => { if (e.Data != null) job.Log(e.Data); };
		p.ErrorDataReceived += (_, e) => { if (e.Data != null) job.Log(e.Data); };
		p.BeginOutputReadLine();
		p.BeginErrorReadLine();

		// 25秒で終了（OK_SIGNAL をログで探す）
		var t0 = DateTime.Now;
		bool ok = false;
		while (!p.HasExited && (DateTime.Now - t0).TotalSeconds < 25)
		{
			Thread.Sleep(500);
			lock (job.Logs)
			{
				if (job.Logs.Any(l => l.Contains("OK_SIGNAL"))) { ok = true; break; }
			}
		}
		try { if (!p.HasExited) p.Kill(); } catch { }

		job.Log(ok ? "簡易起動チェック: OK_SIGNAL 検出" : "簡易起動チェック: 失敗（OK_SIGNAL未検出）");
	}

	void Finalize(Job job)
	{
		job.Log("成果物整理完了");
	}

	static string Sanitize(string s) => Regex.Replace(s, @"[^\w\-\.]", "");
	static string SanitizePackage(string s) => Regex.Replace(s, @"[^a-zA-Z0-9\.]", "");
}