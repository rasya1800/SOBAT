using System;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Models
{
    public class T_SOB_HIST_TRANSACTION
    {
        [Key]
        public int ID_ { get; set; }
        public int ID_CUST { get; set; }
        public int POINT { get; set; }
        public string? DIREC { get; set; }        // '+' atau '-'
        public string? SOURCE_ { get; set; }      // "Voucher", "TopUp", dsb
        public int? ID_VOUCHER { get; set; }
        public string? ID_TRX { get; set; }       // kalau string, sesuaikan tipe
        public int? CREATE_BY { get; set; }
        public DateTime CREATE_DATE { get; set; }
    }
}
