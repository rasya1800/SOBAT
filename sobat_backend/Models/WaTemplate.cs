using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("template")]
    public class WaTemplate
    {
        [Key]
        [Column("code_template")]
        public string CodeTemplate { get; set; } = string.Empty;

        [Column("id_template")]
        public string? IdTemplate { get; set; }  // varchar(100)

        [Column("param")]
        public int? Param { get; set; }          // int

        [Column("copy_button")]
        public int CopyButton { get; set; }      // int
    }
}
