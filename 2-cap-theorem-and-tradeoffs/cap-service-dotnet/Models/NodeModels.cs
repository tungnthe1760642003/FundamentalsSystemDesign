using System.Text.Json.Serialization;

namespace CapServiceDotNet.Models
{
    // DTO (Data Transfer Object) để định nghĩa cấu trúc dữ liệu trả về cho số dư (Balance)
    public record BalanceResponse(
        [property: JsonPropertyName("balance")] int Balance,
        [property: JsonPropertyName("nodeName")] string NodeName,
        [property: JsonPropertyName("servedBy")] string ServedBy,
        [property: JsonPropertyName("mode")] string Mode,
        [property: JsonPropertyName("timestamp")] string Timestamp
    );

    // DTO kết quả của yêu cầu chuyển tiền (Transfer)
    public record TransferResponse(
        [property: JsonPropertyName("status")] string Status,
        [property: JsonPropertyName("message")] string Message,
        [property: JsonPropertyName("newBalance")] int NewBalance,
        [property: JsonPropertyName("duration")] string Duration
    );

    // DTO kết quả đồng bộ dữ liệu (Sync)
    public record SyncResponse(
        [property: JsonPropertyName("status")] string Status
    );

    // DTO nhận dữ liệu chuyển tiền từ Client
    public class TransferRequest
    {
        [JsonPropertyName("amount")]
        public string? Amount { get; set; }
    }

    // DTO nhận yêu cầu đồng bộ nội bộ giữa các Node
    public class SyncRequest
    {
        [JsonPropertyName("amount")]
        public int Amount { get; set; }
    }
}
