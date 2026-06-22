using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CapServiceDotNet.Models;
using CapServiceDotNet.Services;

namespace CapServiceDotNet.Controllers
{
    [ApiController]
    [Route("")] // Đặt gốc route trống, các route bên dưới sẽ chỉ định rõ tiền tố api/ hoặc internal/
    public class NodeController : ControllerBase
    {
        private readonly NodeService _nodeService;
        private readonly ILogger<NodeController> _logger;

        public NodeController(NodeService nodeService, ILogger<NodeController> logger)
        {
            _nodeService = nodeService;
            _logger = logger;
        }

        // POST /api/transfer - Chuyển tiền (Ghi dữ liệu)
        [HttpPost("api/transfer")]
        public async Task<IActionResult> Transfer([FromBody] TransferRequest request)
        {
            // Parse dữ liệu số lượng tiền gửi lên tương tự NestJS
            if (request == null || string.IsNullOrEmpty(request.Amount) || !int.TryParse(request.Amount, out int amount))
            {
                return BadRequest(new { message = "Invalid amount" });
            }

            try
            {
                var result = await _nodeService.TransferAsync(amount);
                return Ok(result);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                // Trả về lỗi 503 Service Unavailable khi đứt kết nối trong chế độ CP
                return StatusCode(503, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi không mong muốn khi thực hiện giao dịch: {Message}", ex.Message);
                return StatusCode(500, new { message = "Internal Server Error" });
            }
        }

        // GET /api/balance - Truy vấn số dư (Đọc dữ liệu)
        [HttpGet("api/balance")]
        public IActionResult GetBalance()
        {
            _logger.LogInformation("Nhận yêu cầu truy vấn số dư.");
            var result = _nodeService.GetBalance();
            return Ok(result);
        }

        // POST /internal/sync - Endpoint nội bộ để đồng bộ dữ liệu chéo giữa các node
        [HttpPost("internal/sync")]
        public IActionResult Sync([FromBody] SyncRequest request)
        {
            _logger.LogInformation("Nhận yêu cầu đồng bộ nội bộ: +{Amount}", request.Amount);
            var result = _nodeService.ApplySync(request.Amount);
            return Ok(result);
        }
    }
}
