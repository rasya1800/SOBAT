using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_POINT")]
    public class M_SOB_POINT
    {
        [Key] public int ID_ { get; set; }

        [Required] public int POINT { get; set; }              // not null
        [Column("CODE_")] public string? CODE_ { get; set; }   // varchar(50)
        [Column("TYPE_")] public string? TYPE_ { get; set; }   // varchar(20)
        public int NILAI_POINT { get; set; }                   // not null
        public int? DISPLAY_POINT { get; set; }     // int, not null  ✅ (bukan decimal?)

        public string? HADIAH { get; set; }                    // varchar(250)
        public bool? STATUS { get; set; }                      // bit
        public bool? STATUS_API { get; set; }                  // bit
        public int? USERUPDATE { get; set; }                   // int
        public DateTime? LASTUPDATE { get; set; }              // datetime
    }
}
