
// Models/M_SOB_APPUSER_REFRESH_TOKEN.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_APPUSER_REFRESH_TOKEN")]
    public class M_SOB_APPUSER_REFRESH_TOKEN
    {
        [Key, Column("ID")] public int ID { get; set; }
        [Column("APPUSER_ID")] public int APPUSER_ID { get; set; }
        [Column("TOKENHASH"), MaxLength(88)] public string TOKENHASH { get; set; } = default!;
        [Column("TOKENSALT"), MaxLength(24)] public string TOKENSALT { get; set; } = "-";
        [Column("EXPIRES_AT")] public DateTime EXPIRES_AT { get; set; }
        [Column("CREATED_AT")] public DateTime CREATED_AT { get; set; }
        [Column("CREATED_BY_IP"), MaxLength(64)] public string? CREATED_BY_IP { get; set; }
        [Column("USER_AGENT"), MaxLength(256)] public string? USER_AGENT { get; set; }
        [Column("REVOKED_AT")] public DateTime? REVOKED_AT { get; set; }
        [Column("REPLACED_BY_TOKENHASH"), MaxLength(88)] public string? REPLACED_BY_TOKENHASH { get; set; }
        [Column("IS_REVOKED")] public bool IS_REVOKED { get; set; }
    }
}