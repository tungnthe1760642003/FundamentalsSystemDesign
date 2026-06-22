using System;
using Microsoft.Extensions.Logging;

namespace ProcessServiceDotNet.Services
{
    public class ProcessService
    {
        private readonly ILogger<ProcessService> _logger;

        public ProcessService(ILogger<ProcessService> logger)
        {
            _logger = logger;
        }

        // Bước 1: Làm rõ yêu cầu (Requirements Clarification)
        public object Clarify(string systemName)
        {
            _logger.LogInformation("Clarifying requirements for: {SystemName}", systemName);
            
            return new
            {
                step = "1. Requirements Clarification",
                functional = new[]
                {
                    $"Core feature for {systemName} (e.g., shorten URL & redirect)",
                    "Custom alias support",
                    "Link expiration"
                },
                nonFunctional = new[]
                {
                    "High Availability: 99.99% (redirects must never fail)",
                    "Low Latency: < 50ms for redirects",
                    "Scalability: Support 100M new URLs per month",
                    "Read-heavy: 10:1 Read-to-Write ratio"
                }
            };
        }

        // Bước 2: Ước lượng quy mô hệ thống (Back-of-the-envelope Estimation)
        public object Estimate(long newUrlsPerMonth)
        {
            _logger.LogInformation("Estimating scale for new URLs per month: {NewUrlsPerMonth}", newUrlsPerMonth);

            // 1 tháng = 30 ngày = 2.592.000 giây (ở đây NestJS ước lượng là 2.500.000 giây để tính nhanh)
            double secondsInMonth = 30 * 24 * 3600; // 2,592,000 giây
            long writeQps = (long)Math.Ceiling(newUrlsPerMonth / secondsInMonth);
            long readQps = writeQps * 10; // Tỷ lệ đọc:ghi là 10:1

            // Giả định mỗi URL lưu trữ chiếm 500 bytes (Base62 hash, long URL, ngày tạo...)
            double storagePerMonthGb = (newUrlsPerMonth * 500.0) / (1024.0 * 1024.0 * 1024.0);
            double storageFor10YearsTb = (storagePerMonthGb * 12.0 * 10.0) / 1024.0;

            string conclusion = (writeQps + readQps) > 1000
                ? "Recommendation: Distributed NoSQL + Redis Cache required (Cần NoSQL phân tán và Redis Cache)"
                : "Recommendation: Relational DB with Read Replicas might be enough (Cơ sở dữ liệu quan hệ kết hợp Read Replicas là đủ)";

            return new
            {
                step = "2. Back-of-the-envelope Estimation",
                input = new
                {
                    newUrlsPerMonth = newUrlsPerMonth
                },
                results = new
                {
                    writeQps = writeQps,
                    readQps = readQps,
                    peakQps = (writeQps + readQps) * 5,
                    storageFor10Years = $"{storageFor10YearsTb:F2} TB" // Định dạng 2 số thập phân tương đương toFixed(2)
                },
                conclusion = conclusion
            };
        }

        // Bước 3: Thiết kế kiến trúc tổng thể (High-level Design)
        public object GetHighLevelDesign()
        {
            _logger.LogInformation("Generating High-Level Design");
            
            return new
            {
                step = "3. High-Level Design",
                components = new[]
                {
                    "Load Balancer",
                    "Web Servers (API Nodes)",
                    "Key-Value Store (Cassandra/DynamoDB)",
                    "Distributed Cache (Redis)",
                    "Hash Generator Service (Base62 + Zookeeper)"
                },
                diagram = @"
graph TD
    Client((Users)) --> LB[Load Balancer]
    LB --> API[API Servers]
    API --> Cache[(Redis)]
    API --> DB[(NoSQL DB)]
    API --> HashGen[Hash Generator / Zookeeper]
"
            };
        }

        // Bước 4: Tinh chỉnh chi tiết & giải quyết nút thắt cổ chai (Deep Dive & Bottlenecks)
        public object DeepDive()
        {
            _logger.LogInformation("Analyzing bottlenecks");
            
            return new
            {
                step = "4. Deep Dive & Bottlenecks",
                issues = new[]
                {
                    new
                    {
                        component = "Hash Generation",
                        problem = "Base62 collisions and performance bottleneck (Trùng lặp hash và nghẽn hiệu năng)",
                        solution = "Pre-generate hashes using an offline Key Generation Service (KGS) (Tạo sẵn mã hash bằng KGS chạy offline)"
                    },
                    new
                    {
                        component = "Database",
                        problem = "Latency is too high for redirects (Độ trễ truy vấn quá cao cho chuyển hướng link)",
                        solution = "Aggressive caching with Redis using LRU eviction policy (80/20 rule) (Sử dụng Redis cache cấu hình thu hồi LRU theo quy luật 80/20)"
                    }
                },
                expertTip = "Focus heavily on the read path since URL shorteners are extremely read-heavy (10:1). (Hãy tập trung tối ưu hóa đường đọc vì hệ thống URL shortener có tải đọc cực cao gấp 10 lần tải ghi)."
            };
        }
    }
}
