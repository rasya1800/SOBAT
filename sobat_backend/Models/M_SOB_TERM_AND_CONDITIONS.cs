using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_TERM_AND_CONDITIONS", Schema = "dbo")]
    public class M_SOB_TERM_AND_CONDITIONS
    {
        [Key]
        [Column("ID_")]
        public int ID_ { get; set; }

        [Column("NO_URUT")]
        public int NO_URUT { get; set; }

        [Column("TITLE_TNC")]
        public string? TITLE_TNC { get; set; }

        [Column("DESC_TNC")]
        public string? DESC_TNC { get; set; }

        [Column("STATUS")]
        public bool STATUS { get; set; }

        [Column("USERUPDATE")]
        public int? USERUPDATE { get; set; }

        [Column("LASTUPDATE")]
        public DateTime? LASTUPDATE { get; set; }
    }
}
