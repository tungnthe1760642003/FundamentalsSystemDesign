using System;
using System.Diagnostics;
using System.Threading;

namespace StatusServiceDotNet.Services
{
    // Lớp StatusService chứa logic xử lý nghiệp vụ (Business Logic).
    // Ở .NET, chúng ta đăng ký Service này dưới dạng Singleton trong DI Container (Program.cs)
    // để nó duy trì trạng thái như _requestCount và _startTime xuyên suốt vòng đời ứng dụng.
    public class StatusService
    {
        // Sử dụng Interlocked cho _requestCount vì ASP.NET Core xử lý đa luồng (Multi-threading),
        // khác với Node.js chạy đơn luồng (Single-thread). Điều này giúp tránh tranh chấp dữ liệu (Race Condition).
        private int _requestCount = 0;
        private readonly DateTime _startTime = DateTime.UtcNow;

        // Lấy hostname của máy / container đang chạy
        private readonly string _hostname = Environment.MachineName;

        public object GetStatus()
        {
            // Tăng số lượng request một cách an toàn đa luồng
            Interlocked.Increment(ref _requestCount);

            return new
            {
                status = "ok",
                servedBy = _hostname,
                timestamp = DateTime.UtcNow.ToString("o") // Định dạng ISO 8601 tương đương toISOString() trong JS
            };
        }

        public object RunHeavyCalculation(int iterations)
        {
            var stopwatch = Stopwatch.StartNew();
            double result = 0;

            // Thực hiện tính toán nặng để stress CPU tương tự thuật toán ở NestJS
            for (int i = 0; i < iterations; i++)
            {
                result += Math.Sqrt(i) * Math.Atan(i);
            }

            stopwatch.Stop();
            long durationMs = stopwatch.ElapsedMilliseconds;

            Interlocked.Increment(ref _requestCount);

            return new
            {
                servedBy = _hostname,
                duration = $"{durationMs}ms",
                iterations = iterations,
                result = "completed"
            };
        }

        public object GetMetrics()
        {
            Interlocked.Increment(ref _requestCount);

            // Tính uptime bằng giây
            double uptimeSeconds = Math.Floor((DateTime.UtcNow - _startTime).TotalSeconds);

            // Lấy lượng bộ nhớ RAM mà tiến trình đang chiếm dụng thực tế (Working Set) quy đổi ra MB
            // Trong .NET, WorkingSet64 đại diện cho lượng bộ nhớ vật lý được gán cho tiến trình.
            long workingSetBytes = Process.GetCurrentProcess().WorkingSet64;
            double memoryUsageMB = Math.Round((double)workingSetBytes / 1024 / 1024, 2);

            return new
            {
                servedBy = _hostname,
                requestCount = _requestCount,
                uptimeSeconds = uptimeSeconds,
                memoryUsageMB = memoryUsageMB,
                timestamp = DateTime.UtcNow.ToString("o")
            };
        }
    }
}
