// Models/M_SOB_ITEM_GROUP.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_ITEM_GROUP")] // opsional, biar pasti map ke nama tabel yang sama
    public class M_SOB_ITEM_GROUP
    {
        [Key]
        public int ID_ { get; set; }

        public string? GROUP_ { get; set; }        // varchar(50)
        public string? NAME_GROUP { get; set; }    // varchar(50)
        public string? PREFIX { get; set; }        // varchar(10)
        public int? PREFIX_NO { get; set; }        // int (nullable)
        public bool? ISACTIVE { get; set; }        // bit (nullable)
        public int? CREATE_BY { get; set; }        // int (nullable)
        public DateTime? CREATE_DATE { get; set; } // datetime (nullable)
    }
}
