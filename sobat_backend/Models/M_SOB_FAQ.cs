using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_FAQ", Schema = "dbo")]
    public class M_SOB_FAQ
    {
        [Key]
        [Column("ID_")]
        public int ID_ { get; set; }

        [Column("QUESTION")]
        [MaxLength(250)]
        public string? QUESTION { get; set; }

        [Column("ANSWER")]
        public string? ANSWER { get; set; }   // bisa HTML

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
