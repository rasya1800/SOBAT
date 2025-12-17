using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_APPCONFIG", Schema = "dbo")]
    public class M_SOB_APPCONFIG
    {
        [Key]
        [Column("ID")]
        public int ID { get; set; }

        [Column("PLATFORM")]
        [MaxLength(20)]
        public string PLATFORM { get; set; } = default!; // ANDROID | IOS

        [Column("PACKAGENAME")]
        [MaxLength(150)]
        public string PACKAGENAME { get; set; } = default!;

        [Column("LATESTVERSION")]
        [MaxLength(32)]
        public string LATESTVERSION { get; set; } = default!; // e.g. 1.4.2

        [Column("VERSIONCODE")]
        public int VERSIONCODE { get; set; } = 0;

        [Column("UPDATETYPE")]
        [MaxLength(20)]
        public string UPDATETYPE { get; set; } = default!; // FORCE | OPTIONAL | NONE

        [Column("UPDATEURL")]
        [MaxLength(500)]
        public string UPDATEURL { get; set; } = default!;

        [Column("MESSAGE")]
        [MaxLength(500)]
        public string? MESSAGE { get; set; }

        [Column("HASHCHECKSUM")]
        [MaxLength(128)]
        public string? HASHCHECKSUM { get; set; }

        [Column("ISACTIVE")]
        public bool ISACTIVE { get; set; } = true;

        [Column("CREATEBY")]
        public int CREATEBY { get; set; } = 0;

        [Column("CREATEDAT")]
        public DateTime CREATEDAT { get; set; }

        [Column("UPDATEBY")]
        public int UPDATEBY { get; set; } = 0;

        [Column("UPDATEDAT")]
        public DateTime UPDATEDAT { get; set; }
    }
}
