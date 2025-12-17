namespace sobat_backend.Models
{
    public class ProductCatalogDto
    {
        public string NameProduct { get; set; } = "";
        public string? LinkProduct { get; set; }
        public string? Description { get; set; }
        public bool Status { get; set; }
        public int? UserUpdate { get; set; }
        public string? ImageBase64 { get; set; }  // ← dari Flutter
    }
}
