namespace sobat_backend.Models
{
    public class DeviceTokenDto
    {
        public int CustomerId { get; set; }
        public string Token { get; set; } = string.Empty;
        public int? UserId { get; set; } // optional, untuk audit create_by
        public string? Platform { get; set; } // 👈 tambahkan ini
    }

    public class NotificationDto
    {
        public int CustomerId { get; set; }
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public Dictionary<string, string>? Data { get; set; }
    }
}
