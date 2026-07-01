# Giải thích Toàn bộ Hệ thống — Từ Số Không (Bản Hoàn Chỉnh)

> Dành cho người **chưa biết gì**: Docker là gì, Container là gì, DNS là gì, HTTP là gì.
> Mọi thứ đều được giải thích bằng ngôn ngữ đời thường trước khi đi vào code.

---

## Mục lục

- [Phần 0 — 8 khái niệm nền cần hiểu trước](#phần-0)
- [Phần 1 — Tại sao cần Load Balancer?](#phần-1)
- [Phần 2 — compose.yaml giải thích từng dòng](#phần-2)
- [Phần 3 — nginx.conf giải thích từng dòng](#phần-3)
- [Phần 4 — Dockerfile giải thích từng dòng](#phần-4)
- [Phần 5 — Program.cs giải thích từng dòng](#phần-5)
- [Phần 6 — StatusController.cs giải thích từng dòng](#phần-6)
- [Phần 7 — Luồng đi đầy đủ của 1 request](#phần-7)
- [Phần 8 — Các chỉ số hiệu năng](#phần-8)
- [Phần 9 — Tổng kết](#phần-9)

---

## Phần 0 — 8 khái niệm nền cần hiểu trước

### 0.1. HTTP là gì?

HTTP (HyperText Transfer Protocol) là **ngôn ngữ** mà máy tính dùng để nói chuyện với nhau qua mạng.
Giống như khi bạn vào tiệm ăn: bạn gọi món (request), nhà bếp làm và mang ra (response).

```
Client (PowerShell) gửi REQUEST:
  GET /api/metrics        ← "Tôi muốn lấy dữ liệu metrics"

Server trả về RESPONSE:
  HTTP 200 OK             ← "OK, đây là dữ liệu"
  { "servedBy": "abc123" }
```

| Phương thức | Ý nghĩa |
|-------------|---------|
| GET | Lấy dữ liệu (không thay đổi gì trên server) |
| POST | Gửi dữ liệu lên (tạo mới) |
| PUT/PATCH | Cập nhật |
| DELETE | Xóa |

| Mã trạng thái | Ý nghĩa |
|--------------|---------|
| 200 OK | Thành công |
| 404 Not Found | Không tìm thấy |
| 500 Internal Server Error | Server lỗi |

### 0.2. IP Address là gì?

**IP = địa chỉ nhà** của một thiết bị trong mạng. Không có 2 thiết bị cùng IP.

```
Máy Windows của bạn:   192.168.1.5
Container Nginx:        172.20.0.2
Container Service-1:    172.20.0.3
Container Service-2:    172.20.0.4
```

### 0.3. Port là gì?

Nếu IP là địa chỉ nhà, **Port = số cửa/phòng** trong tòa nhà đó.

```
Cùng 1 máy (172.20.0.2) nhưng nhiều cổng:
  172.20.0.2:80    → Nginx đang chờ ở đây
  172.20.0.3:3000  → Status Service đang chờ ở đây
```

### 0.4. DNS là gì? (Domain Name System)

**DNS = danh bạ điện thoại** dịch tên → địa chỉ IP. Con người nhớ tên dễ hơn số.

```
Bạn gõ: google.com
DNS hỏi: "google.com" có IP là gì?
DNS trả: 142.250.185.78
Máy kết nối đến 142.250.185.78
```

Trong Docker, có DNS nội bộ riêng tại địa chỉ cố định 127.0.0.11:
```
Nginx hỏi DNS: "status-service" có IP là gì?
DNS trả: 172.20.0.3, 172.20.0.4, 172.20.0.5 ... (tất cả container của service đó)
```

### 0.5. Container là gì? Khác gì máy ảo?

**Máy ảo (VM):** Như xây 5 tòa nhà riêng biệt — mỗi cái có móng, tường, mái riêng.
Tốn nhiều tài nguyên, khởi động chậm (phút).

**Container:** Như 5 quầy bán trong cùng 1 tòa nhà — dùng chung nền tảng (OS kernel),
nhưng mỗi quầy có không gian, menu, nhân viên riêng. Nhẹ hơn, khởi động nhanh (giây).

```
Máy Windows (OS thật)
  └── Docker Engine (như "tòa nhà")
        ├── Container Nginx      (quầy 1)
        ├── Container Service-1  (quầy 2)
        ├── Container Service-2  (quầy 3)
        ├── Container Service-3  (quầy 4)
        ├── Container Service-4  (quầy 5)
        └── Container Service-5  (quầy 6)
```

Mỗi container: file system riêng, process riêng, IP riêng. Dùng chung OS kernel của Windows.

### 0.6. Docker là gì?

Docker là **phần mềm** giúp tạo và quản lý container.

```
Dockerfile = công thức làm bánh
Image      = cái bánh thành phẩm (đóng gói app + mọi thứ cần thiết)
Container  = ăn bánh (chạy image)
```

Không có Docker: "Code chạy trên máy tôi nhưng không chạy trên server."
Có Docker: đóng gói 1 lần, chạy được ở bất kỳ đâu có Docker.

### 0.7. Docker Compose là gì?

Khi app cần nhiều container phối hợp, chạy tay từng cái rất phức tạp.
**Docker Compose** = file `compose.yaml` + lệnh `docker compose up` → tự động tạo tất cả.

### 0.8. Nginx là gì?

Nginx (đọc là "engine-x") là phần mềm đa năng:
- **Web server:** trả về file HTML, CSS, JS
- **Reverse proxy:** đứng trước app server, chuyển tiếp request
- **Load balancer:** chia request ra nhiều server ← vai trò trong bài này

```
Client → Nginx (Load Balancer) → [Service-1, Service-2, ..., Service-5]
```

---

## Phần 1 — Tại sao cần Load Balancer?

### Vấn đề: 1 máy chủ có giới hạn

```
1 server xử lý tối đa 200 request/giây.

Bình thường (100 req/s):   OK ✅
Flash sale (2000 req/s):   Quá tải → chậm → timeout → sập ❌
```

**Scale dọc (Vertical):** Mua máy mạnh hơn
- Vẫn là 1 máy → 1 điểm chết (SPOF — Single Point of Failure): máy đó chết → sập hoàn toàn
- Đến lúc không thể mạnh hơn nữa

**Scale ngang (Horizontal):** Thêm nhiều máy + Load Balancer
```
Client → Nginx → Service-1 (~200 req/s)
               → Service-2 (~200 req/s)
               → Service-3 (~200 req/s)
               → Service-4 (~200 req/s)
               → Service-5 (~200 req/s)
Tổng: ~1000 req/s ✅  |  1 node chết → 4 còn lại vẫn chạy ✅
```

**Yêu cầu để scale ngang:** Service phải **stateless** — không lưu state vào bộ nhớ local.
Bất kỳ node nào cũng xử lý được bất kỳ request nào.

---

## Phần 2 — compose.yaml giải thích từng dòng

File `compose.yaml` là **bản thiết kế** — nói cho Docker biết cần tạo ra những gì.

### Lệnh khởi động

```bash
docker compose up -d --build --scale status-service=5
```

| Flag | Ý nghĩa |
|------|---------|
| `up` | Tạo và khởi động tất cả container |
| `-d` | **Detached mode** — chạy nền, không chiếm terminal. Không có `-d` → terminal bị kẹt hiển thị log |
| `--build` | Rebuild image từ code trước khi chạy. Không có `--build` → dùng image cũ dù code đã thay đổi |
| `--scale status-service=5` | Chạy 5 bản copy của service "status-service" |

---

### Dòng 1-6 — Comment (không có tác dụng)

```yaml
# Kiến trúc: Nginx là cổng vào duy nhất, round-robin xuống các status-service
# Lệnh khởi chạy: docker compose up -d --build --scale status-service=5
# Lệnh dọn dẹp: docker compose down -v
```

Dòng bắt đầu bằng `#` = comment, Docker bỏ qua hoàn toàn.

---

### Dòng 8 — Tên project

```yaml
name: 0-core-concepts-and-metrics-csharp
```

Docker dùng tên này làm **prefix** cho mọi thứ tạo ra. `docker ps` thực tế:

```
NAMES
0-core-concepts-and-metrics-csharp-status-service-1
0-core-concepts-and-metrics-csharp-status-service-2
0-core-concepts-and-metrics-csharp-status-service-3
0-core-concepts-and-metrics-csharp-status-service-4
0-core-concepts-and-metrics-csharp-status-service-5
0-core-concepts-and-metrics-csharp-nginx
```

`docker network ls`:
```
NETWORK ID     NAME                                        DRIVER
03b9fc70dcc3   0-core-concepts-and-metrics-csharp-network bridge
```

Công thức:
```
Container:  <name>-<tên_service>-<số_thứ_tự>
Network:    <name>-<tên_network>
```

Không có `name` → Docker lấy tên thư mục (`.docker`) làm prefix → dễ nhầm với project khác.

---

### Dòng 10 — services

```yaml
services:
```

Danh sách các loại container cần chạy. Mỗi "service" = 1 loại container.
Bạn có thể scale (nhân bản) 1 service thành nhiều container bằng `--scale`.

---

### Service 1: nginx

```yaml
  nginx:
    image: nginx:alpine
```

Dùng image có sẵn từ hub.docker.com — không cần build.
- `nginx` = tên phần mềm
- `:alpine` = chạy trên Alpine Linux (distro siêu nhẹ ~5MB, thay vì Ubuntu ~80MB)

```yaml
    container_name: 0-core-concepts-and-metrics-csharp-nginx
```

Đặt tên cố định. Nginx chỉ có 1 bản (không scale) nên đặt tên cố định được.
Status-service scale 5 bản → KHÔNG đặt `container_name` (5 cái không thể cùng tên).

```yaml
    ports:
      - "8080:80"
```

Cú pháp: `"PORT_NGOÀI:PORT_TRONG_CONTAINER"`

```
Bạn gọi localhost:8080
  ↓ Docker port mapping
Container Nginx đang nghe port 80
```

Vì sao 2 số khác nhau? Port 80 trên Windows có thể đã bị dùng bởi IIS/app khác.
Map ra 8080 để tránh xung đột.

```yaml
    volumes:
      - ./nginx.conf:/etc/nginx/conf.d/default.conf:ro
```

Cú pháp: `"ĐƯỜNG_DẪN_TRÊN_MÁY:ĐƯỜNG_DẪN_TRONG_CONTAINER:chế_độ"`

| Phần | Nghĩa |
|------|-------|
| `./nginx.conf` | File trong thư mục `.docker/` trên máy bạn |
| `/etc/nginx/conf.d/default.conf` | Nơi Nginx đọc cấu hình bên trong container |
| `:ro` | read-only — container chỉ đọc, không sửa được |

Sửa `nginx.conf` trên máy → restart container → Nginx đọc cấu hình mới.

```yaml
    restart: unless-stopped
```

| Giá trị | Khi nào restart |
|---------|----------------|
| `unless-stopped` | Tự restart nếu crash, trừ khi bạn `docker stop` chủ động |
| `always` | Luôn restart kể cả sau `docker stop` |
| `no` | Không bao giờ (mặc định) |
| `on-failure` | Chỉ khi exit code khác 0 |

```yaml
    networks:
      - 0-core-concepts-and-metrics-csharp-network
```

Tham gia network nội bộ. Container chỉ giao tiếp được với container cùng network.

---

### Service 2: status-service

```yaml
  status-service:
```

Tên `status-service` là **cực kỳ quan trọng** — đây chính là tên Nginx hỏi DNS:
```
Nginx hỏi Docker DNS: "status-service ở đâu?"
→ Docker DNS tìm tất cả container có tên service = "status-service"
→ Trả về danh sách IP của chúng
```

Nếu đổi tên thành `api-server` → phải đổi `nginx.conf` thành `http://api-server:3000`.

```yaml
    build:
      context: ../status-service
```

Tự build từ code, không dùng image có sẵn.
- `context: ../status-service` = thư mục chứa source code C# và Dockerfile
- Docker đọc `Dockerfile` trong đó để biết cách build
- Kết quả: tạo ra image `0-core-concepts-and-metrics-csharp-status-service`

```yaml
    expose:
      - "3000"
```

**`expose` KHÁC với `ports`:**

| | `expose` | `ports` |
|-|----------|---------|
| Ai truy cập được | Container cùng network | Ai cũng được (kể cả Windows host) |
| Dùng khi nào | Backend nội bộ | Cổng công khai |

Status-service chỉ cần Nginx gọi → `expose` là đủ.
Nếu dùng `ports: "3001:3000"` → máy Windows vào thẳng được, bỏ qua Nginx → lỗ hổng.

---

### Dòng 35-37 — Khai báo Network

```yaml
networks:
  0-core-concepts-and-metrics-csharp-network:
    name: 0-core-concepts-and-metrics-csharp-network
```

Tạo mạng ảo riêng (như LAN ảo) cho project này.
`DRIVER: bridge` = loại network phổ biến nhất trong Docker.
"Bridge" = virtual switch ảo, các container cắm vào để nói chuyện với nhau.

Container trong network này: nhìn thấy nhau, có DNS server riêng tại `127.0.0.11`,
bị cô lập với container của project Docker khác.

---

### `--scale status-service=5` tạo ra gì?

```
Container 1: ...status-service-1  → IP: 172.20.0.3
Container 2: ...status-service-2  → IP: 172.20.0.4
Container 3: ...status-service-3  → IP: 172.20.0.5
Container 4: ...status-service-4  → IP: 172.20.0.6
Container 5: ...status-service-5  → IP: 172.20.0.7
```

Docker DNS tự ghi:
```
"status-service" → [172.20.0.3, 172.20.0.4, 172.20.0.5, 172.20.0.6, 172.20.0.7]
```

Không cần config thêm gì. Docker tự làm hết.

---

## Phần 3 — nginx.conf giải thích từng dòng

### Dòng 9 — server block

```nginx
server {
```

Nginx có thể chạy nhiều server ảo (như nhiều website trên 1 máy, phân biệt bằng tên miền).
Ở đây chỉ cần 1 server phục vụ tất cả request.

### Dòng 12 — Port lắng nghe

```nginx
    listen 80;
```

```
Bạn gọi localhost:8080
  ↓ compose.yaml: ports "8080:80"
Docker chuyển vào container Nginx port 80
  ↓ nginx.conf: listen 80
Nginx nhận request
```

### Dòng 16 — Chỉ định DNS server

```nginx
    resolver 127.0.0.11 valid=1s;
```

Dòng **quan trọng nhất** để round-robin hoạt động.

| Phần | Ý nghĩa |
|------|---------|
| `resolver` | Nginx dùng DNS server nào để tra tên |
| `127.0.0.11` | Địa chỉ cố định của Docker DNS trong mọi container |
| `valid=1s` | Kết quả DNS được cache 1 giây rồi hỏi lại |

`valid=60s` → Nginx nhớ 60 giây → node bị kill vẫn nhận request thêm 60s → lỗi.
`valid=1s` → Tối đa 1 giây sau khi kill node, Nginx thấy danh sách IP mới.

### Dòng 18 — location block

```nginx
    location / {
```

`/` = khớp với MỌI URL: `/`, `/api/status`, `/api/metrics`, `/api/heavy`...

### Dòng 21 — Biến $backend (kỹ thuật quan trọng nhất)

```nginx
        set $backend "http://status-service:3000";
```

**CÁCH VIẾT SAI:**
```nginx
proxy_pass http://status-service:3000;
```
Nginx resolve DNS **1 lần** lúc khởi động → chỉ nhớ 1 IP → mãi gửi đến 1 container.

**CÁCH VIẾT ĐÚNG (dùng biến):**
```nginx
set $backend "http://status-service:3000";
proxy_pass $backend;
```
`proxy_pass` qua biến → Nginx **buộc phải** hỏi DNS lại mỗi request.
→ Mỗi request nhận danh sách IP đã xoay vòng → round-robin thật sự.

Đây là "quirk" của Nginx:
```
proxy_pass tên trực tiếp → resolve lúc load config (1 lần duy nhất)
proxy_pass qua biến      → resolve lúc runtime (mỗi request)
```

### Dòng 22 — Forward request

```nginx
        proxy_pass $backend;
```

Nginx lấy request từ client, forward đến IP trong `$backend`,
nhận response, trả về client. Client không biết ai đang xử lý — chỉ thấy Nginx.

### Dòng 25-27 — Headers

```nginx
        proxy_set_header Host $host;
```

`Host` = tên miền client gõ (ví dụ: `localhost`).
Nginx giữ lại header này thay vì tự đặt thành địa chỉ backend.

```nginx
        proxy_set_header X-Real-IP $remote_addr;
```

Bình thường container chỉ thấy IP của Nginx (đứng giữa), không thấy IP client.
`X-Real-IP` truyền IP thật của client xuống container để logging, rate-limiting.

```nginx
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
```

Ghi lại chuỗi IP đã đi qua nếu có nhiều tầng proxy: `"192.168.1.5, 10.0.0.1"`.

---

### Vì sao Round-Robin xảy ra?

```
5 container: A(.3), B(.4), C(.5), D(.6), E(.7)

Request 1: Nginx hỏi DNS → DNS trả [.3,.4,.5,.6,.7] → chọn .3 → Container A
Request 2: Nginx hỏi DNS → DNS trả [.4,.5,.6,.7,.3] → chọn .4 → Container B
Request 3: Nginx hỏi DNS → DNS trả [.5,.6,.7,.3,.4] → chọn .5 → Container C
Request 4: DNS trả [.6,.7,.3,.4,.5] → Container D
Request 5: DNS trả [.7,.3,.4,.5,.6] → Container E
Request 6: DNS trả [.3,.4,.5,.6,.7] → Container A (lặp lại)
```

Docker DNS tự xoay vòng thứ tự. Nginx luôn chọn phần tử đầu. Kết quả = round-robin.
Không cần thuật toán gì ở Nginx. Tất cả nhờ DNS.

---

## Phần 4 — Dockerfile giải thích từng dòng

Dockerfile = công thức để Docker build image (đóng gói app thành "hộp" chạy được bất kỳ đâu).

### Khái niệm Multi-stage Build

Dockerfile này dùng **2 stage**:
```
Stage 1 (builder):    .NET SDK (~500MB) → compile code → tạo file .dll
Stage 2 (production): .NET Runtime (~100MB) → chạy file .dll đã compile
```

Image cuối chỉ chứa Stage 2 → nhẹ hơn, ít attack surface hơn.

### Stage 1 — Build

```dockerfile
# syntax=docker/dockerfile:1
```
Khai báo dùng cú pháp Dockerfile version 1 (hỗ trợ `--mount=type=cache`).

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS builder
```
- `FROM` = bắt đầu từ base image này
- `mcr.microsoft.com/dotnet/sdk:8.0-alpine` = .NET 8 SDK trên Alpine Linux
- `AS builder` = đặt tên stage này là "builder" (stage 2 sẽ copy từ đây)

```dockerfile
WORKDIR /app
```
Đặt thư mục làm việc = `/app`. Mọi lệnh sau chạy trong `/app`. Tương đương `cd /app`.

```dockerfile
COPY status-service.csproj ./
RUN --mount=type=cache,target=/root/.nuget/packages dotnet restore
```

Tại sao copy `.csproj` trước, rồi mới copy source code?

Docker cache từng bước (layer). Nếu `.csproj` không đổi → skip `dotnet restore`
(không tải lại NuGet packages). Nếu copy source trước → mỗi lần sửa code →
cache bị vô hiệu → phải `dotnet restore` lại từ đầu → chậm.

`--mount=type=cache` = giữ lại NuGet packages giữa các lần build.
Lần đầu: tải packages (chậm). Lần sau: dùng cache (nhanh).

```dockerfile
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages dotnet publish -c Release -o /out --no-restore
```

- `COPY . .` = copy toàn bộ source code vào `/app`
- `dotnet publish -c Release -o /out` = compile + publish ra `/out`
  - `-c Release` = bản Release (tối ưu performance)
  - `-o /out` = output ra thư mục `/out`
  - `--no-restore` = không restore packages nữa (đã làm ở bước trên)

### Stage 2 — Production

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine
WORKDIR /app
COPY --from=builder /out ./
```

- Image mới, nhẹ hơn — chỉ có ASP.NET Runtime, không có SDK
- `COPY --from=builder /out ./` = lấy file .dll đã compile từ stage "builder"
- Không lấy source code → an toàn hơn

```dockerfile
ENV PORT=3000
EXPOSE 3000
```

- `ENV PORT=3000` = đặt biến môi trường, `Program.cs` đọc biến này
- `EXPOSE 3000` = document rằng container dùng port 3000 (chỉ ghi chú, không thật sự mở)
  - Port thật sự được mở bởi `expose` trong `compose.yaml`

```dockerfile
ENTRYPOINT ["dotnet", "status-service.dll"]
```

Lệnh chạy khi container khởi động: `dotnet status-service.dll`.
`dotnet` = .NET runtime, `status-service.dll` = file app đã compile.

---

## Phần 5 — Program.cs giải thích từng dòng

`Program.cs` = điểm khởi đầu của app ASP.NET Core. Chạy đầu tiên khi container start.

```csharp
var builder = WebApplication.CreateBuilder(args);
```
Khởi tạo ASP.NET Core framework với cấu hình mặc định.

```csharp
builder.Services.AddControllers();
```
Đăng ký Controllers với framework. Không có dòng này → routing không hoạt động → 404 mọi request.

```csharp
var port = Environment.GetEnvironmentVariable("PORT") ?? "3000";
builder.WebHost.UseUrls($"http://+:{port}");
```

- `GetEnvironmentVariable("PORT")` = đọc biến môi trường `PORT` (Dockerfile đặt = 3000)
- `?? "3000"` = nếu PORT không tồn tại → dùng "3000" làm mặc định
- `UseUrls("http://+:3000")` = lắng nghe tất cả IP tại port 3000
  - `+` = tất cả network interface (0.0.0.0), không chỉ localhost

Tại sao đọc từ biến môi trường thay vì hardcode?
- Linh hoạt: đổi port mà không cần sửa code và rebuild image
- Dockerfile đặt `ENV PORT=3000`, nhưng có thể override: `docker run -e PORT=8000 ...`

```csharp
var app = builder.Build();
app.MapControllers();   // kích hoạt routing cho Controllers
app.Run();              // vòng lặp chờ request (chạy mãi cho đến khi bị kill)
```

---

## Phần 6 — StatusController.cs giải thích từng dòng

```csharp
using System.Diagnostics;        // Cần để dùng Stopwatch
using Microsoft.AspNetCore.Mvc;  // Cần để dùng [ApiController], Ok(), IActionResult...
```

### Class declaration

```csharp
[ApiController]    // Đánh dấu đây là Web API controller
[Route("api")]     // Tất cả endpoint có prefix /api
public class StatusController : ControllerBase
```

- `[ApiController]` = bật các tính năng tự động: validation, error response, binding
- `[Route("api")]` = mọi method trong class có URL bắt đầu bằng `/api`
- `ControllerBase` = class cha cung cấp `Ok()`, `BadRequest()`, `NotFound()`...

### Biến của class

```csharp
private static int _requestCount;
```

- `static` = biến thuộc về **class** (= 1 process), không phải per-instance
- Mỗi container = 1 process riêng → `_requestCount` của container-1 tách biệt container-2
- Đây là lý do `requestCount` khác nhau khi Nginx xoay sang container khác

```csharp
private static readonly DateTime _startTime = DateTime.UtcNow;
```

- `readonly` = chỉ gán 1 lần, không đổi sau đó
- Ghi lại thời điểm process start → dùng tính uptime
- `DateTime.UtcNow` = giờ UTC (không phụ thuộc timezone của máy)

```csharp
private readonly ILogger<StatusController> _logger;
public StatusController(ILogger<StatusController> logger) => _logger = logger;
```

ASP.NET Core tự inject (Dependency Injection) logger vào controller.
Xem log: `docker logs 0-core-concepts-and-metrics-csharp-status-service-1`

---

### Endpoint 1: GET /api/status

```csharp
[HttpGet("status")]              // URL: GET /api/status
public IActionResult GetStatus()
{
    Interlocked.Increment(ref _requestCount);
```

**Tại sao không viết `_requestCount++` ?**

ASP.NET Core xử lý nhiều request **đồng thời** (parallel) trên thread pool.
Tưởng tượng 2 thread cùng chạy `_requestCount++` khi count = 5:

```
Không có Interlocked (SAI):
  Thread 1: đọc count = 5
  Thread 2: đọc count = 5     ← Thread 1 chưa ghi xong
  Thread 1: ghi count = 6
  Thread 2: ghi count = 6     ← lẽ ra phải là 7! Mất 1 count.

Với Interlocked.Increment (ĐÚNG):
  Thread 1: lock → đọc 5 → ghi 6 → unlock
  Thread 2: đợi → lock → đọc 6 → ghi 7 → unlock
  Kết quả đúng: 7
```

`Interlocked.Increment` = **atomic operation** — CPU đảm bảo chỉ 1 thread thực hiện tại 1 thời điểm.

```csharp
    var hostname = Environment.MachineName;
```

Trong Docker, `MachineName` = 12 ký tự đầu của Container ID.
Ví dụ: `c396a64c93a9`, `420c903e48ff`, `7516ceb66688`.
Đây là "chữ ký" xác định container nào đang xử lý request.

```csharp
    return Ok(new {
        status = "ok",
        servedBy = hostname,
        timestamp = DateTime.UtcNow.ToString("o"),  // format ISO 8601: "2026-07-01T03:05:06Z"
    });
    // Ok() = HTTP 200 kèm body JSON
}
```

---

### Endpoint 2: GET /api/heavy

```csharp
[HttpGet("heavy")]
public IActionResult RunHeavy([FromQuery] long load = 1_000_000)
```

- `[FromQuery]` = tham số đọc từ URL: `/api/heavy?load=5000000`
- `load = 1_000_000` = mặc định 1 triệu vòng lặp nếu không truyền
- `1_000_000` = C# cho phép `_` để đọc dễ hơn (tương đương `1000000`)

```csharp
    var sw = Stopwatch.StartNew();   // bắt đầu đồng hồ

    double result = 0;
    for (long i = 0; i < load; i++)
    {
        result += Math.Sqrt(i) * Math.Atan(i);
        // Math.Sqrt = căn bậc 2, Math.Atan = arctan
        // 2 phép tính "đắt" về CPU — mô phỏng công việc thật như xử lý ảnh
    }

    sw.Stop();   // dừng đồng hồ
```

```csharp
    _ = result;
```

Compiler C# thông minh: nếu `result` không dùng đến → compiler **xóa vòng lặp** luôn (optimization)!
`_ = result` = báo compiler "tôi có dùng result" → compiler giữ lại vòng lặp.
`_` = discard variable (bỏ giá trị nhưng compiler thấy có dùng).

**Mục đích của endpoint này:**
Chứng minh Load Balancer chia đều công việc nặng, không phải chỉ 1 container gánh hết.

---

### Endpoint 3: GET /api/metrics

```csharp
    var usedBytes = GC.GetTotalMemory(forceFullCollection: false);
```

- `GC` = Garbage Collector — bộ dọn rác của .NET, tự động giải phóng memory không dùng
- `GetTotalMemory(false)` = đo memory đang dùng mà **KHÔNG chạy GC trước**

**Tại sao `false` thay vì `true`?**
- `true` → GC chạy → "stop the world" dừng mọi thread vài ms → request bị delay → số đo bị sai
- `false` → đo thực tế, không ảnh hưởng performance

```csharp
    var memoryUsageMB = Math.Round(usedBytes / 1024.0 / 1024.0, 2);
```

Đổi bytes → MB:
```
1 KB = 1,024 bytes
1 MB = 1,024 KB = 1,048,576 bytes
Math.Round(..., 2) = làm tròn 2 chữ số thập phân: 2.29000 → 2.29
```

```csharp
    var uptimeSeconds = (long)(DateTime.UtcNow - _startTime).TotalSeconds;
```

`DateTime.UtcNow - _startTime` = khoảng thời gian từ container start đến giờ.
`.TotalSeconds` = đổi sang số giây (double).
`(long)` = ép kiểu sang số nguyên, bỏ phần thập phân.

**Vì sao các container có `uptimeSeconds` khác nhau?**
```
Container-1 start lúc 10:00:00 → uptimeSeconds = 67
Container-2 start lúc 10:00:23 → uptimeSeconds = 44   ← khởi động muộn hơn
```
Docker không start tất cả container cùng 1 lúc → uptime khác nhau là bình thường.

**Vì sao `requestCount` khác nhau?**
```
Lần 1: servedBy=c396a64c93a9  requestCount=2  uptimeSeconds=12
Lần 2: servedBy=c396a64c93a9  requestCount=3  uptimeSeconds=13  ← cùng container A, +1 request
Lần 3: servedBy=420c903e48ff  requestCount=4  uptimeSeconds=67  ← container B khác, uptime khác
Lần 4: servedBy=7516ceb66688  requestCount=4  uptimeSeconds=67  ← container C khác nữa
Lần 5: servedBy=7516ceb66688  requestCount=5  uptimeSeconds=67  ← cùng container C, +1 request
```

---

## Phần 7 — Luồng đi đầy đủ của 1 request

Khi bạn gõ:
```powershell
Invoke-RestMethod -Uri http://localhost:8080/api/metrics
```

```
BƯỚC 1 — PowerShell gửi HTTP request
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  Tạo: GET /api/metrics HTTP/1.1
  Kết nối TCP đến localhost:8080

BƯỚC 2 — Docker port mapping
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  Docker nghe port 8080 (compose.yaml: ports "8080:80")
  Chuyển tiếp vào port 80 của container Nginx

BƯỚC 3 — Nginx nhận, kiểm tra rules
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  nginx.conf: listen 80 → nhận request
  URL "/api/metrics" khớp location / { }
  Thực thi: set $backend = "http://status-service:3000"

BƯỚC 4 — Nginx hỏi Docker DNS
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  nginx.conf: resolver 127.0.0.11
  Nginx gửi DNS query: "status-service → IP?"
  Docker DNS tìm tất cả container có service name = "status-service"
  DNS trả: [172.20.0.5, 172.20.0.3, 172.20.0.7, 172.20.0.4, 172.20.0.6]
           (thứ tự đã xoay vòng so với request trước — đây là round-robin)
  Nginx chọn IP đầu tiên: 172.20.0.5

BƯỚC 5 — Nginx forward request
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  Nginx mở kết nối TCP đến 172.20.0.5:3000
  Gắn headers: Host, X-Real-IP, X-Forwarded-For
  Gửi request đến container

BƯỚC 6 — ASP.NET Core xử lý
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  Container 172.20.0.5 (MachineName = "420c903e48ff")
  Kestrel (web server nội bộ của ASP.NET) nhận request tại port 3000
  Routing: GET /api/metrics → [Route("api")] + [HttpGet("metrics")] → GetMetrics()
  Thực thi:
    Interlocked.Increment(_requestCount)   ← tăng từ 3 lên 4
    GC.GetTotalMemory(false) = 2,404,352 bytes → 2.29 MB
    uptimeSeconds = (giờ hiện tại - lúc container start) = 67 giây
    MachineName = "420c903e48ff"
  Trả về HTTP 200 + JSON

BƯỚC 7 — Response đi ngược lại
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  Container → Nginx → Docker port mapping → PowerShell

PowerShell hiển thị:
  servedBy      : 420c903e48ff
  requestCount  : 4
  uptimeSeconds : 67
  memoryUsageMB : 2.29
  timestamp     : 2026-07-01T03:05:06.7471522Z
```

---

## Phần 8 — Các chỉ số hiệu năng

### 8.1. Scalability — Khả năng mở rộng

| Loại | Cách làm | Ưu điểm | Nhược điểm |
|------|----------|---------|-----------|
| **Vertical (Scale dọc)** | Nâng cấp CPU/RAM máy | Đơn giản | Giới hạn vật lý, SPOF, downtime khi nâng cấp |
| **Horizontal (Scale ngang)** | Thêm máy + LB | Không giới hạn, không SPOF | Service phải stateless |

**Stateless vs Stateful:**
- **Stateless:** Không lưu state vào bộ nhớ local. Mọi node xử lý được mọi request.
  Status service trong bài là stateless.
- **Stateful:** Lưu session/dữ liệu vào RAM → node chết → mất dữ liệu → không scale ngang được.

### 8.2. Availability — Tỉ lệ thời gian hoạt động

```
99%     = sập 3.65 ngày/năm
99.9%   = sập 8.7 giờ/năm     (three nines)
99.99%  = sập 52 phút/năm     (four nines)
99.999% = sập 5.25 phút/năm   (five nines)
```

**SPOF (Single Point of Failure):** 1 node → node chết = toàn bộ sập.
**Redundancy:** 5 nodes → 1 chết → 4 còn lại → vẫn 100% availability.

**Failover (passive health check trong bài này):**
1. Node bị kill → không trả lời
2. Nginx gửi request → nhận lỗi connection refused
3. Nginx đánh dấu node "unhealthy"
4. Docker DNS xóa IP của node sau ≤1 giây (`valid=1s`)
5. Nginx hỏi DNS lại → nhận 4 IP → tự động không gửi đến node chết

### 8.3. Latency — Độ trễ (đừng dùng Average)

```
100 request, response time:
  98 request: 10ms mỗi cái
  2 request:  5000ms mỗi cái

Average = 109ms  ← trông OK
P99     = 5000ms ← 1% người dùng chờ 5 giây!
```

10 triệu request/ngày: 1% = **100,000 request** tệ mỗi ngày.

**Percentiles:**
```
P50 = 10ms   → 50% request hoàn thành trong 10ms (median)
P95 = 800ms  → 95% request hoàn thành trong 800ms
P99 = 5000ms → 99% request hoàn thành trong 5000ms
```

Luôn dùng P95/P99 để monitor production, không dùng Average.

### 8.4. Throughput — Lưu lượng xử lý

```
Throughput = Requests Per Second (RPS)

1 node  → ~200 RPS
5 nodes → ~950 RPS  (lý thuyết 1000, thực tế -5% overhead)
```

**Mối quan hệ Latency ↔ Throughput:**

| Tình huống | Latency | Throughput |
|-----------|---------|-----------|
| Scale ngang 1→5 node | ↓ giảm | ↑ tăng |
| 1 node bị quá tải | ↑↑ vọt → timeout | ↓↓ giảm |

### 8.5. Consistency — Tính nhất quán dữ liệu

Bài này không có vấn đề consistency (không có shared database).

Khi thêm database:
```
Client A viết vào DB Primary:  name = "Minh"  (10:00:00.000)
                                      ↓ replication lag 50ms
Client B đọc từ DB Replica:    name = ""       (10:00:00.020 — chưa sync)
                                name = "Minh"  (10:00:00.060 — đã sync)
```

→ **Eventual Consistency**: cuối cùng nhất quán, nhưng có độ trễ.
→ CAP Theorem: Consistency + Availability + Partition Tolerance — chỉ được 2 trong 3.

---

## Phần 9 — Tổng kết

### "Nginx tự biết chia request" — 3 thứ phối hợp

```
1. Docker DNS (tự động)
   ├─ Mỗi container join network → tự đăng ký vào DNS nội bộ (127.0.0.11)
   ├─ Scale 5 → DNS có 5 bản ghi IP cho tên "status-service"
   └─ Mỗi lần trả lời DNS → xoay vòng thứ tự IP (round-robin)

2. nginx.conf: resolver + set $backend
   ├─ resolver 127.0.0.11 → Nginx biết hỏi DNS Docker ở đâu
   └─ set $backend → ép Nginx hỏi DNS mỗi request, không cache hostname

3. compose.yaml: expose (không phải ports)
   └─ Status service chỉ mở trong network nội bộ
   └─ Nginx là Single Entry Point duy nhất từ ngoài vào
```

### Nếu thiếu bất kỳ thứ nào

| Thiếu | Hậu quả |
|-------|---------|
| `resolver 127.0.0.11` | Nginx không biết hỏi DNS ở đâu → không resolve được → lỗi |
| `set $backend` (dùng proxy_pass trực tiếp) | DNS resolve 1 lần lúc start → mãi đến 1 container |
| `networks` ở cả 2 service | Nginx và status-service không giao tiếp được |
| `expose` thay bằng `ports` ở status-service | Ai cũng vào thẳng được, bỏ qua Nginx → lỗ hổng |
| `Interlocked.Increment` | Race condition → requestCount bị sai khi nhiều request đồng thời |
| `GC.GetTotalMemory(false)` | Dùng `true` → GC trigger → latency tăng đột biến khi đo metrics |
| `valid=1s` quá lớn | Node chết vẫn nhận request trong thời gian cache còn hiệu lực |

---

*Đọc song song với source code:*
- [compose.yaml](file:///d:/SystemDesign/FundamentalsSystemDesign/sd-1-fundamentals-of-system-design-0-core-concepts-and-metrics/2-csharp/.docker/compose.yaml)
- [nginx.conf](file:///d:/SystemDesign/FundamentalsSystemDesign/sd-1-fundamentals-of-system-design-0-core-concepts-and-metrics/2-csharp/.docker/nginx.conf)
- [Dockerfile](file:///d:/SystemDesign/FundamentalsSystemDesign/sd-1-fundamentals-of-system-design-0-core-concepts-and-metrics/2-csharp/status-service/Dockerfile)
- [Program.cs](file:///d:/SystemDesign/FundamentalsSystemDesign/sd-1-fundamentals-of-system-design-0-core-concepts-and-metrics/2-csharp/status-service/Program.cs)
- [StatusController.cs](file:///d:/SystemDesign/FundamentalsSystemDesign/sd-1-fundamentals-of-system-design-0-core-concepts-and-metrics/2-csharp/status-service/StatusController.cs)
