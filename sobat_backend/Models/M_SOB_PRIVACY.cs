// Models/M_SOB_PRIVACY.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_PRIVACY", Schema = "dbo")]
    public class M_SOB_PRIVACY
    {
        [Key]
        [Column("ID_")]
        public int ID_ { get; set; }

        [Column("TITLE_TNC")]
        [MaxLength(250)]
        public string? TITLE_TNC { get; set; }

        [Column("DESC_TNC")]
        public string? DESC_TNC { get; set; }  // HTML/rich text boleh panjang

        [Column("ISACTIVE")]
        public bool? ISACTIVE { get; set; }

        [Column("USERUPDATE")]
        public int? USERUPDATE { get; set; }

        [Column("LASTUPDATE")]
        public DateTime? LASTUPDATE { get; set; }

        [Column("NO_URUT")]
        public int? NO_URUT { get; set; }
    }
}
