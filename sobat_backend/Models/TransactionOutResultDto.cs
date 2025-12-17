using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Keyless] // <-- WAJIB untuk result set SP
    public class TransactionOutResultDto
    {
        [Column("keterangan")]
        public string Keterangan { get; set; }

        [Column("DOC_NO")]
        public string DocNo { get; set; }
    }
}
