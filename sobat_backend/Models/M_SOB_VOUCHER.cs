using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_VOUCHER")]
    public class M_SOB_VOUCHER
    {
        [Key]
        public int ID_VOUCHER { get; set; }

        public int? ID_GROUP { get; set; }                 // FK -> M_SOB_ITEM_GROUP.ID_
        [StringLength(50)] public string? ID_GENERATE { get; set; }  // batch id
        [StringLength(50)] public string? CODE_VOUCHER { get; set; }

        public int? POIN { get; set; }
        public bool? ISUSED { get; set; }

        public int? CREATE_BY { get; set; }
        public DateTime? CREATE_DATE { get; set; }

        public int? REDEEM_BY { get; set; }
        public DateTime? REDEEM_DATE { get; set; }
    }
}
