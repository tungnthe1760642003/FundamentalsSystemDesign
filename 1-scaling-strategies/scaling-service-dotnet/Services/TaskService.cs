using System;
using System.Diagnostics;

namespace ScalingServiceDotNet.Services
{
    // Lớp TaskService đóng vai trò xử lý các tác vụ CPU stress.
    // Lớp này được đăng ký dưới dạng Singleton trong Program.cs để tái sử dụng xuyên suốt ứng dụng.
    public class TaskService
    {
        private readonly string _hostname = Environment.MachineName;

        // Logic — stress CPU để so sánh việc nâng cấp phần cứng (Vertical Scaling) hoặc tăng số lượng máy chủ (Horizontal Scaling).
        public object RunHeavyCalculation(int iterations)
        {
            var stopwatch = Stopwatch.StartNew();
            double result = 0;

            // Thực hiện vòng lặp tính toán để stress CPU tương tự code NestJS.
            for (int i = 0; i < iterations; i++)
            {
                result += Math.Sqrt(i) * Math.Atan(i);
            }

            stopwatch.Stop();
            long durationMs = stopwatch.ElapsedMilliseconds;

            Console.WriteLine($"[{_hostname}] Heavy task completed in {durationMs}ms");

            return new
            {
                servedBy = _hostname,
                duration = $"{durationMs}ms",
                iterations = iterations,
                result = "completed"
            };
        }

        // Logic — endpoint health check để load balancer (Nginx) nhận biết node nào đang phục vụ request.
        public object GetStatus()
        {
            return new
            {
                status = "ok",
                servedBy = _hostname,
                timestamp = DateTime.UtcNow.ToString("o")
            };
        }
    }
}
