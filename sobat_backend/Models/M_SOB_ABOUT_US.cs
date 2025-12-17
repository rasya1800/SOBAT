// Models/M_SOB_ABOUT_US.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_ABOUT_US", Schema = "dbo")]
    public class M_SOB_ABOUT_US
    {
        [Key]
        [Column("ID_")]
        public int ID_ { get; set; }

        [Column("ABOUT_DESC")]
        public string? ABOUT_DESC { get; set; }   // boleh simpan HTML

        [Column("USERUPDATE")]
        public int? USERUPDATE { get; set; }

        [Column("LASTUPDATE")]
        public DateTime? LASTUPDATE { get; set; }
    }
}
