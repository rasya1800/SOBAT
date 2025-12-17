using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_DEVICE_TOKEN")] // nama tabel kapital
    public class M_SOB_DEVICE_TOKEN
    {
        [Column("ID")]
        public int ID { get; set; }

        [Column("ID_CUST")]
        public int ID_CUST { get; set; }

        [Column("DEVICE_TOKEN")]
        public string DEVICE_TOKEN { get; set; } = string.Empty;

        [Column("DEVICE_PLATFORM")]
        public string DEVICE_PLATFORM { get; set; } = string.Empty;

        [Column("CREATE_DATE")]
        public DateTime CREATE_DATE { get; set; } = DateTime.Now;

        [Column("CREATE_BY")]
        public int? CREATE_BY { get; set; }

        [Column("UPDATE_DATE")]
        public DateTime UPDATE_DATE { get; set; } = DateTime.Now;

        [Column("UPDATE_BY")]
        public int? UPDATE_BY { get; set; }
    }
}
