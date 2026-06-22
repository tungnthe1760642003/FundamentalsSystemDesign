# --- Stage 1: Build ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy file project và restore dependencies
COPY ["status-service-dotnet.csproj", "./"]
RUN dotnet restore "status-service-dotnet.csproj"

# Copy toàn bộ source code và build
COPY . .
RUN dotnet publish "status-service-dotnet.csproj" -c Release -o /app/publish /p:UseAppHost=false

# --- Stage 2: Runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Cấu hình ASP.NET Core lắng nghe cổng 3000 giống bản NestJS
ENV ASPNETCORE_URLS=http://+:3000
EXPOSE 3000

ENTRYPOINT ["dotnet", "status-service-dotnet.dll"]
