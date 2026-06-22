using StatusServiceDotNet.Services;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký các Controller vào DI Container
builder.Services.AddControllers();

// Đăng ký StatusService dưới dạng Singleton.
// Singleton nghĩa là chỉ có duy nhất 1 instance của StatusService được tạo ra và dùng chung
// cho toàn bộ ứng dụng, giúp duy trì giá trị biến đếm requestCount xuyên suốt.
builder.Services.AddSingleton<StatusService>();

// Thêm OpenAPI (Swagger/SwaggerUI) để kiểm tra tài liệu API
builder.Services.AddOpenApi();

var app = builder.Build();

// Cấu hình Pipeline xử lý HTTP Request (Middleware pipeline)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Bỏ UseHttpsRedirection khi chạy Docker / Local testing để tránh lỗi chuyển hướng HTTPS/HTTP
// app.UseHttpsRedirection();

app.UseAuthorization();

// Ánh xạ các Controller định tuyến đường dẫn API
app.MapControllers();

// Bắt đầu lắng nghe request
app.Run();

