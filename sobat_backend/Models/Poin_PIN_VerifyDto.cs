namespace sobat_backend.Models
{
    public class PinVerifyRequestDto
    {
        public int ID_CUST { get; set; }         // parameter masuk
        public string PIN { get; set; } = default!;
    }

    public class ApiResponse
    {
        public bool Success { get; set; }
        public string Code { get; set; } = "";
        public string Message { get; set; } = "";
        public object? Data { get; set; }
        public int? AttemptsLeft { get; set; }
    }

}
