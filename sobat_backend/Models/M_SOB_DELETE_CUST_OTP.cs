using System;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Models
{
    public class M_SOB_DELETE_CUST_OTP
    {
        [Key]
        public long DELETE_ID { get; set; }          // BIGINT IDENTITY PK

        // --- mirror kolom dari M_SOB_CUST_OTP ---
        public int ID_CUST_OTP { get; set; }
        public string? NO_HP { get; set; }
        public string? PIN { get; set; }
        public string? OTP { get; set; }
        public DateTime? REGISTER_DATETIME { get; set; }
        public int? ATTEMPT { get; set; }
        public bool? ISBLOCKED { get; set; }

        // --- kolom audit arsip ---
        public DateTime DELETED_AT { get; set; }     // default GETDATE() di DB
        public int? DELETED_BY { get; set; }
        public string? DELETE_REASON { get; set; }
    }
}
