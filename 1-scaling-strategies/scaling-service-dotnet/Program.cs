using ScalingServiceDotNet.Services;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký các Controller vào DI Container
builder.Services.AddControllers();

// Đăng ký TaskService dưới dạng Singleton để duy trì trạng thái của dịch vụ.
builder.Services.AddSingleton<TaskService>();

// Thêm OpenAPI (Swagger/SwaggerUI)
builder.Services.AddOpenApi();

var app = builder.Build();

// Cấu hình Middleware pipeline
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

