using Microsoft.AspNetCore.Mvc;
using StatusServiceDotNet.Services;

namespace StatusServiceDotNet.Controllers
{
    // [ApiController] giúp tự động hóa một số hành vi của API như validation DTO, trả về HTTP 400 nếu dữ liệu lỗi.
    // [Route("api")] thiết lập tiền tố đường dẫn giống như @Controller("api") trong NestJS.
    [ApiController]
    [Route("api")]
    public class StatusController : ControllerBase
    {
        private readonly StatusService _statusService;
        private readonly ILogger<StatusController> _logger;

        // Constructor Injection: .NET Core sẽ tự động tìm kiếm StatusService đã đăng ký trong Program.cs
        // và truyền vào đây (Dependency Injection).
        public StatusController(StatusService statusService, ILogger<StatusController> logger)
        {
            _statusService = statusService;
            _logger = logger;
        }

        // GET: /api/status
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            _logger.LogInformation("Nhận yêu cầu kiểm tra trạng thái (Status check).");
            var result = _statusService.GetStatus();
            return Ok(result); // Trả về HTTP 200 kèm JSON body
        }

        // GET: /api/heavy?load=10000000
        [HttpGet("heavy")]
        public IActionResult HandleHeavyTask([FromQuery] string? load)
        {
            // Parse tham số query tương tự NestJS. Mặc định là 10.000.000 vòng lặp.
            if (!int.TryParse(load, out int iterations))
            {
                iterations = 10_000_000;
            }

            _logger.LogInformation("Bắt đầu xử lý tác vụ tính toán nặng với {Iterations} vòng lặp.", iterations);
            var result = _statusService.RunHeavyCalculation(iterations);
            return Ok(result);
        }

        // GET: /api/metrics
        [HttpGet("metrics")]
        public IActionResult GetMetrics()
        {
            _logger.LogInformation("Nhận yêu cầu truy vấn metrics.");
            var result = _statusService.GetMetrics();
            return Ok(result);
        }
    }
}
