using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("M_SOB_WORKER_LOG")]
    public class M_SOB_WORKER_LOG
    {
        [Key] // ✅ wajib
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID_LOG { get; set; }
        public string WORKER_NAME { get; set; } = string.Empty;
        public string? JOB_NAME { get; set; }
        public DateTime START_TIME { get; set; } = DateTime.Now;
        public DateTime? END_TIME { get; set; }
        public string? STATUS { get; set; }
        public string? MESSAGE { get; set; }
        public string? RESPONSE_BODY { get; set; }
        public DateTime CREATED_AT { get; set; } = DateTime.Now;
    }
}
