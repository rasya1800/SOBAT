using Microsoft.EntityFrameworkCore;
using sobat_backend.Models;

namespace sobat_backend.Data
{
    public class WaApiContext : DbContext
    {
        public WaApiContext(DbContextOptions<WaApiContext> options) : base(options) { }

        public DbSet<WaKonfigurasi> Konfigurasi => Set<WaKonfigurasi>();
        public DbSet<WaTemplate> Template => Set<WaTemplate>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WaKonfigurasi>().ToTable("konfigurasi");
            modelBuilder.Entity<WaTemplate>().ToTable("template");
        }
    }
}
