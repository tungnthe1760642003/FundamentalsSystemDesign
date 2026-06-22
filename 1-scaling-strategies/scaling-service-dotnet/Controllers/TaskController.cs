using Microsoft.AspNetCore.Mvc;
using ScalingServiceDotNet.Services;

namespace ScalingServiceDotNet.Controllers
{
    // [ApiController] giúp tự động hóa việc xác thực dữ liệu đầu vào.
    // [Route("api")] thiết lập tiền tố đường dẫn giống với controller NestJS.
    [ApiController]
    [Route("api")]
    public class TaskController : ControllerBase
    {
        private readonly TaskService _taskService;
        private readonly ILogger<TaskController> _logger;

        // Constructor Injection để tiêm TaskService và Logger vào controller.
        public TaskController(TaskService taskService, ILogger<TaskController> logger)
        {
            _taskService = taskService;
            _logger = logger;
        }

        // GET: /api/heavy?load=50000000
        [HttpGet("heavy")]
        public IActionResult HandleHeavyTask([FromQuery] string? load)
        {
            if (!int.TryParse(load, out int iterations))
            {
                iterations = 10_000_000;
            }

            _logger.LogInformation("Nhận yêu cầu tính toán nặng với {Iterations} vòng lặp.", iterations);
            var result = _taskService.RunHeavyCalculation(iterations);
            return Ok(result);
        }

        // GET: /api/status
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            _logger.LogInformation("Nhận yêu cầu kiểm tra trạng thái node.");
            var result = _taskService.GetStatus();
            return Ok(result);
        }
    }
}
