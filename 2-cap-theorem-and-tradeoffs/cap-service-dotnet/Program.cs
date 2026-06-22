using CapServiceDotNet.Services;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký các Controller vào DI Container
builder.Services.AddControllers();

// Đăng ký HttpClient để thực hiện các cuộc gọi API chéo giữa các Node
builder.Services.AddHttpClient();

// Đăng ký NodeService dưới dạng Singleton.
// Service này duy trì số dư balance in-memory nên bắt buộc phải là Singleton để tránh mất dữ liệu giữa các request.
builder.Services.AddSingleton<NodeService>();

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

