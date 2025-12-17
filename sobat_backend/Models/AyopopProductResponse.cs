using System.Collections.Generic;
using static sobat_backend.Controllers.PointsController;

namespace sobat_backend.Models   // 👈 namespace bisa kamu sesuaikan
{
    public sealed class AyopopProductResponse
    {
        public bool Success { get; set; }
        public int Count { get; set; }
        public List<PoinProductDto> Data { get; set; } = new();
    }
}
