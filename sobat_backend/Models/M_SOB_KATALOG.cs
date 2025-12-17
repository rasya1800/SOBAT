// Models/M_SOB_KATALOG.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Models
{
    public class M_SOB_KATALOG
    {
        [Key]
        public int ID_ { get; set; }
        public string NAME_PRODUCT { get; set; } = "";
        public string? LINK_PRODUCT { get; set; }
        public byte[]? IMAGE_ { get; set; }
        public string? DESCRIPTION { get; set; }
        public bool STATUS { get; set; }
        public int? USERUPDATE { get; set; }      // ← was string?, ganti ke int?
        public DateTime? LASTUPDATE { get; set; }
    }
}
