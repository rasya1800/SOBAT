namespace sobat_backend.Models
{
    public class Base64ImageDto
    {
        public string ImageBase64 { get; set; } = "";   // bisa "data:image/png;base64,AAA..."
        public string? Description { get; set; }        // opsional: update deskripsi
        public string? LinkProduct { get; set; }        // opsional
        public bool? Status { get; set; }               // opsional
        public int? UserUpdate { get; set; }            // opsional
    }
}