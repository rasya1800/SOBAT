// Models/M_SOB_APPUSER.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_APPUSER")]
    public class M_SOB_APPUSER
    {
        [Key, Column("APPUSER_ID")] public int APPUSER_ID { get; set; }
        [Column("WINLOGINNAME")] public string? WINLOGINNAME { get; set; }
        [Column("NIK")] public string? NIK { get; set; }
        [Column("NAMA")] public string? NAMA { get; set; }
        [Column("EMAIL")] public string? EMAIL { get; set; }
        [Column("ID_DEPT")] public string? ID_DEPT { get; set; }
        [Column("ID_ATASAN")] public int? ID_ATASAN { get; set; }
        [Column("ISACTIVE")] public bool? ISACTIVE { get; set; }
        [Column("DATECREATED")] public DateTime? DATECREATED { get; set; }
        [Column("USERCREATED")] public string? USERCREATED { get; set; }
        [Column("TIMEMODIFIED")] public DateTime? TIMEMODIFIED { get; set; }
        [Column("USERMODIFIED")] public string? USERMODIFIED { get; set; }
        [Column("SITE")] public string? SITE { get; set; }
        [Column("SUPER_USER")] public bool SUPER_USER { get; set; }
        [Column("PASSWORD_HASH")] public string? PASSWORD_HASH { get; set; }
    }
}