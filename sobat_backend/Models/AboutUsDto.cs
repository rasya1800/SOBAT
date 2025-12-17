// Dtos/AboutUsDtos.cs
using System;

namespace sobat_backend.Dtos
{
    public class AboutUsListItemDto
    {
        public int id { get; set; }
        public string? aboutDesc { get; set; }
        public int? userUpdate { get; set; }
        public DateTime? lastUpdate { get; set; }
    }

    public class AboutUsCreateDto
    {
        public string? aboutDesc { get; set; }    // boleh HTML
        public int? userUpdate { get; set; }
    }

    public class AboutUsUpdateDto
    {
        public string? aboutDesc { get; set; }    // boleh HTML
        public int? userUpdate { get; set; }
    }
}
