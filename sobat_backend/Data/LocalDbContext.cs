using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace sobat_backend.Data
{
    public class LocalDbContext : DbContext
    {
        public LocalDbContext(DbContextOptions<LocalDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Kirim email menggunakan msdb.dbo.sp_send_dbmail
        /// </summary>
      
    }
}
