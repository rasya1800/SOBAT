using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Dtos
{

    public class FaqUpsertDto
    {
        public int? Id { get; set; }              // null/0 = insert, >0 = update

        [Required, MaxLength(250)]
        public string Question { get; set; } = string.Empty;

        // Bisa teks biasa / HTML
        public string? Answer { get; set; }

        public bool IsActive { get; set; } = true;

        // isi dari user login (opsional)
        public int? UserUpdate { get; set; }

        public int? nourut { get; set; }
    }
}
