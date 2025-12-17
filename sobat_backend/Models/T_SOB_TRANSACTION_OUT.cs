// Models/T_SOB_TRANSACTION_OUT.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("T_SOB_TRANSACTION_OUT", Schema = "dbo")]
    public class T_SOB_TRANSACTION_OUT
    {
        [Key]
        [Column("ID_TRX")]
        public int ID_TRX { get; set; }

        [Column("DOC_NO")]
        [MaxLength(30)]
        public string? DOC_NO { get; set; }              // varchar(30), NULL

        [Column("ID_CUST")]
        public int? ID_CUST { get; set; }                // int, NULL

        [Column("ITEM_NO")]
        [MaxLength(30)]
        public string? ITEM_NO { get; set; }             // varchar(30), NULL

        [Column("NO_HP_HADIAH")]
        [MaxLength(30)]
        public string? NO_HP_HADIAH { get; set; }        // varchar(30), NULL

        [Column("POINT")]
        public int? POINT { get; set; }                  // int, NULL

        [Column("NOMINAL_HADIAH", TypeName = "decimal(18,2)")]
        public decimal? NOMINAL_HADIAH { get; set; }     // decimal(18,2), NULL

        [Column("HADIAH")]
        [MaxLength(250)]
        public string? HADIAH { get; set; }              // varchar(250), NULL

        [Column("STATUS_PPOB")]
        [MaxLength(10)]
        public string? STATUS_PPOB { get; set; }         // varchar(10), NULL

        [Column("CREATE_BY")]
        public int? CREATE_BY { get; set; }              // int, NULL

        [Column("CREATE_DATE")]
        public DateTime? CREATE_DATE { get; set; }       // datetime, NULL

        [Column("UPDATE_BY")]
        public int? UPDATE_BY { get; set; }              // int, NULL

        [Column("UPDATE_DATE")]
        public DateTime? UPDATE_DATE { get; set; }       // datetime, NULL

        [Column("ID_POINT")]
        public int? ID_POINT { get; set; }        // nvarchar(50), NULL
    }
}
