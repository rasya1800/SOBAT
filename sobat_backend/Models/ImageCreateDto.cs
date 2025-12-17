// Models/DTOs/ImageDtos.cs
namespace sobat_backend.Models
{
    public class ImageCreateDto
    {
        // base64 boleh berbentuk "data:image/png;base64,AAAA..." atau langsung "AAAA..."
        public string ImageBase64 { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Type { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? UserUpdate { get; set; }
        public int? nourut { get; set; }
    }

    public class ImageListQuery
    {
        public string? Type { get; set; }           // filter type
        public bool? OnlyActive { get; set; }       // default false
        public DateTime? Now { get; set; }          // untuk testing; default DateTime.UtcNow
        public int? nourut { get; set; }

    }

    public class ImageFormDto
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Type { get; set; }          // contoh: banner, promo
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? UserUpdate { get; set; }
        public int? nourut { get; set; }

    }
}
