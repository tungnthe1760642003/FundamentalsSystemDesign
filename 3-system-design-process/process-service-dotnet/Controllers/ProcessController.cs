using Microsoft.AspNetCore.Mvc;
using ProcessServiceDotNet.Services;

namespace ProcessServiceDotNet.Controllers
{
    [ApiController]
    [Route("process")] // Thiết lập tiền tố route chung cho controller
    public class ProcessController : ControllerBase
    {
        private readonly ProcessService _processService;
        private readonly ILogger<ProcessController> _logger;

        public ProcessController(ProcessService processService, ILogger<ProcessController> logger)
        {
            _processService = processService;
            _logger = logger;
        }

        // GET /process/1-clarify?name=URL%20Shortener
        [HttpGet("1-clarify")]
        public IActionResult Clarify([FromQuery] string? name)
        {
            var systemName = name ?? "URL Shortener";
            _logger.LogInformation("Nhận yêu cầu làm rõ yêu cầu cho hệ thống: {SystemName}", systemName);
            var result = _processService.Clarify(systemName);
            return Ok(result);
        }

        // GET /process/2-estimate?newUrls=100000000
        [HttpGet("2-estimate")]
        public IActionResult Estimate([FromQuery] string? newUrls)
        {
            if (!long.TryParse(newUrls, out long newUrlsVal))
            {
                newUrlsVal = 100_000_000;
            }

            _logger.LogInformation("Nhận yêu cầu ước lượng quy mô với {NewUrls} link/tháng.", newUrlsVal);
            var result = _processService.Estimate(newUrlsVal);
            return Ok(result);
        }

        // GET /process/3-design
        [HttpGet("3-design")]
        public IActionResult Design()
        {
            _logger.LogInformation("Nhận yêu cầu lấy thiết kế tổng quan (High-level design).");
            var result = _processService.GetHighLevelDesign();
            return Ok(result);
        }

        // GET /process/4-deep-dive
        [HttpGet("4-deep-dive")]
        public IActionResult DeepDive()
        {
            _logger.LogInformation("Nhận yêu cầu phân tích chi tiết nút thắt cổ chai (Deep dive).");
            var result = _processService.DeepDive();
            return Ok(result);
        }
    }
}
