using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class GenerateController : ControllerBase
{
	private readonly Pipeline _pipeline;

	public GenerateController(Pipeline pipeline)
	{
		_pipeline = pipeline;
	}

	[HttpPost]
	public IActionResult Post([FromBody] GenerateRequest req)
	{
		// ★ あなたの Job コンストラクタに合わせる（次章の修正も適用しておいてください）
		// 例: Job(string workDir, GenerateRequest req)
		var job = new Job(
			workDir: Path.Combine("C:\\PluginDev\\AutoPaperSmith_MVP\\workspace"),
			req: req
		);

		_pipeline.Run(job); // 同期で実行（戻りに成果が入る）

		return Ok(new
		{
			jobId = job.Id,
			status = job.Status.ToString(),
			step = job.Step,
			logs = job.Logs  // もし公開してよければ
		});
	}
}
