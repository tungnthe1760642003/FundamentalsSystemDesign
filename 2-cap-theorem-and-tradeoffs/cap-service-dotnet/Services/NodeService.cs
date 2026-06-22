using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using CapServiceDotNet.Models;

namespace CapServiceDotNet.Services
{
    public class NodeService
    {
        private readonly ILogger<NodeService> _logger;
        private readonly HttpClient _httpClient;

        // Cấu hình của Node đọc từ cấu hình hệ thống / biến môi trường
        private readonly string _mode;      // CP hoặc AP
        private readonly string _nodeName;  // Tên Node (định danh)
        private readonly string[] _peers;   // Danh sách các node đồng nghiệp (peer) trong cụm

        // Số dư tài khoản được lưu in-memory.
        // Dùng `private int` kết hợp `Interlocked` để đảm bảo an toàn đa luồng.
        private int _balance = 0;

        public NodeService(IConfiguration configuration, HttpClient httpClient, ILogger<NodeService> logger)
        {
            _logger = logger;
            _httpClient = httpClient;

            // Đọc cấu hình tương tự như NestJS ConfigService đọc từ process.env
            _mode = configuration["MODE"] ?? "CP";
            _nodeName = configuration["NODE_NAME"] ?? Environment.MachineName;

            var peersEnv = configuration["PEERS"];
            _peers = string.IsNullOrEmpty(peersEnv) 
                ? Array.Empty<string>() 
                : peersEnv.Split(',', StringSplitOptions.RemoveEmptyEntries);

            _logger.LogInformation("Khởi động Node: {NodeName} | Chế độ: {Mode} | Số lượng Peers: {PeerCount}", 
                _nodeName, _mode, _peers.Length);
        }

        // Đọc số dư tài khoản
        public BalanceResponse GetBalance()
        {
            return new BalanceResponse(
                Balance: _balance,
                NodeName: _nodeName,
                ServedBy: Environment.MachineName,
                Mode: _mode,
                Timestamp: DateTime.UtcNow.ToString("o")
            );
        }

        // Xử lý nghiệp vụ chuyển tiền (Ghi dữ liệu)
        public async Task<TransferResponse> TransferAsync(int amount)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            _logger.LogInformation("Đang xử lý giao dịch chuyển tiền: +{Amount} tại Node {NodeName}", amount, _nodeName);

            if (_mode.Equals("CP", StringComparison.OrdinalIgnoreCase))
            {
                // CHẾ ĐỘ CP (Consistency & Partition-tolerance):
                // Yêu cầu tính nhất quán cao. Phải đồng bộ sang TẤT CẢ các node đồng nghiệp thành công
                // trước khi cập nhật số dư cục bộ và trả về kết quả cho Client.
                try
                {
                    await SyncToPeersAsync(amount);
                    
                    // Đồng bộ thành công, cập nhật số dư cục bộ (luồng an toàn)
                    Interlocked.Add(ref _balance, amount);
                    stopwatch.Stop();

                    return new TransferResponse(
                        Status: "success",
                        Message: "Consistency guaranteed (CP) - Giao dịch thành công trên toàn bộ hệ thống.",
                        NewBalance: _balance,
                        Duration: $"{stopwatch.ElapsedMilliseconds}ms"
                    );
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();
                    _logger.LogError("Đồng bộ thất bại trong chế độ CP: {Message}", ex.Message);
                    
                    // Ném ra ngoại lệ để Controller bắt và trả về HTTP 503 (Service Unavailable)
                    // Báo hiệu hệ thống đang có phân mảnh mạng (Network Partition), giao dịch bị hủy để bảo vệ dữ liệu.
                    throw new HttpRequestException(
                        "Network Partition Detected: Cannot guarantee consistency. Transaction aborted to protect data.", 
                        ex, 
                        HttpStatusCode.ServiceUnavailable);
                }
            }
            else
            {
                // CHẾ ĐỘ AP (Availability & Partition-tolerance):
                // Ưu tiên tính sẵn sàng. Cập nhật số dư cục bộ NGAY LẬP TỨC và trả về thành công cho Client.
                // Việc đồng bộ sang các peer khác sẽ được thực hiện bất đồng bộ ở background (Eventual Consistency).
                Interlocked.Add(ref _balance, amount);
                stopwatch.Stop();

                // Chạy đồng bộ ngầm (Fire-and-forget)
                _ = SyncToPeersBackgroundAsync(amount);

                return new TransferResponse(
                    Status: "success",
                    Message: "Availability prioritized (AP). Dữ liệu có thể tạm thời chưa nhất quán giữa các node.",
                    NewBalance: _balance,
                    Duration: $"{stopwatch.ElapsedMilliseconds}ms"
                );
            }
        }

        // Áp dụng dữ liệu đồng bộ từ các node khác gửi tới
        public SyncResponse ApplySync(int amount)
        {
            Interlocked.Add(ref _balance, amount);
            _logger.LogInformation("Đã áp dụng đồng bộ từ Peer: +{Amount}. Số dư mới: {NewBalance}", amount, _balance);
            return new SyncResponse(Status: "synced");
        }

        // Gửi yêu cầu đồng bộ đồng thời tới toàn bộ các Node Peer
        private async Task SyncToPeersAsync(int amount)
        {
            var syncTasks = new List<Task>();

            foreach (var peer in _peers)
            {
                // Tạo một request POST /internal/sync tới mỗi peer
                var peerUrl = $"{peer.TrimEnd('/')}/internal/sync";
                syncTasks.Add(SendSyncRequestAsync(peerUrl, amount));
            }

            // Đợi toàn bộ các tác vụ đồng bộ hoàn thành (tương đương Promise.all trong JS)
            await Task.WhenAll(syncTasks);
        }

        // Phương thức đồng bộ ngầm ở chế độ AP
        private async Task SyncToPeersBackgroundAsync(int amount)
        {
            try
            {
                await SyncToPeersAsync(amount);
                _logger.LogInformation("Đồng bộ ngầm hoàn thành thành công.");
            }
            catch (Exception ex)
            {
                // Ở chế độ AP, nếu đồng bộ thất bại (ví dụ do đứt cáp giữa các container), chúng ta chỉ ghi log cảnh báo
                // và không ảnh hưởng đến Client vì Client đã nhận được phản hồi thành công trước đó.
                _logger.LogWarning("Đồng bộ ngầm thất bại (Đây là hiện tượng bình thường khi có phân mảnh mạng ở chế độ AP): {Message}", ex.Message);
            }
        }

        // Thực hiện cuộc gọi HTTP POST gửi dữ liệu đồng bộ
        private async Task SendSyncRequestAsync(string url, int amount)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2)); // Timeout 2 giây tương đương timeout trong NestJS
            
            // Dùng PostAsJsonAsync để tự động serialize payload thành JSON và gửi đi
            var response = await _httpClient.PostAsJsonAsync(url, new SyncRequest { Amount = amount }, cts.Token);
            response.EnsureSuccessStatusCode(); // Đảm bảo trạng thái HTTP trả về là 2xx thành công
        }
    }
}
