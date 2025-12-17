using System;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Models
{
    public class M_SOB_CUST_OTP
    {
        [Key]
        public int ID_CUST_OTP { get; set; }
        public string NO_HP { get; set; } = default!;
        public string? PIN { get; set; }
        public string? OTP { get; set; }
        public DateTime? REGISTER_DATETIME { get; set; }
        public int? ATTEMPT { get; set; }
        public bool? ISBLOCKED { get; set; }
    }
}
