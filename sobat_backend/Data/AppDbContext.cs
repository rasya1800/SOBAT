using Microsoft.EntityFrameworkCore;
using sobat_backend.Models;
using sobat_backend.Services;

namespace sobat_backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        //customer
        public DbSet<M_SOB_CUST> M_SOB_CUST { get; set; }
        public DbSet<M_SOB_CUST_OTP> M_SOB_CUST_OTP { get; set; }
        public DbSet<M_SOB_CUST_REFRESH_TOKEN> M_SOB_CUST_REFRESH_TOKEN { get; set; }
        public DbSet<M_SOB_DELETE_CUST> M_SOB_DELETE_CUST { get; set; }
        public DbSet<M_SOB_DELETE_CUST_OTP> M_SOB_DELETE_CUST_OTP { get; set; }
        public DbSet<M_SOB_DEVICE_TOKEN> M_SOB_DEVICE_TOKEN { get; set; }

        //voucher
        public DbSet<M_SOB_VOUCHER> M_SOB_VOUCHER { get; set; }
        public DbSet<SP_SOB_INS_TRANSACTION_HIST> SP_SOB_INS_TRANSACTION_HIST { get; set; }

        //POIN
        public DbSet<T_SOB_HIST_TRANSACTION> T_SOB_HIST_TRANSACTION { get; set; }
        public DbSet<SP_SOB_CEK_POINT_CUSTOMER> SP_SOB_CEK_POINT_CUSTOMER { get; set; }
        public DbSet<TransactionOutResultDto> TransactionOutResultDto { get; set; }
        public DbSet<M_SOB_POINT> M_SOB_POINT { get; set; }
        public DbSet<M_SOB_POINT_API> M_SOB_POINT_API { get; set; }
        public DbSet<VW_M_SOB_POINT_ACTIVE> VW_M_SOB_POINT_ACTIVE { get; set; }
        public DbSet<HistPointDto> HistPointDtos { get; set; } = default!;
        public DbSet<T_SOB_TRANSACTION_OUT> T_SOB_TRANSACTION_OUT { get; set; }


        //KATALOG
        public DbSet<M_SOB_KATALOG> M_SOB_KATALOG { get; set; }

        //IMAGES
        public DbSet<M_SOB_IMAGES> M_SOB_IMAGES { get; set; }

        //TERM&COND
        public DbSet<M_SOB_TERM_AND_CONDITIONS> M_SOB_TERM_AND_CONDITIONS { get; set; }

        //PRIVACY
        public DbSet<M_SOB_PRIVACY> M_SOB_PRIVACY { get; set; }

        //FAQ
        public DbSet<M_SOB_FAQ> M_SOB_FAQ { get; set; }

        //ABOUTUS
        public DbSet<M_SOB_ABOUT_US> M_SOB_ABOUT_US { get; set; }


        //M_SOB_APPCONFIG
        public DbSet<M_SOB_APPCONFIG> M_SOB_APPCONFIG { get; set; }


        //appuser
        public DbSet<M_SOB_APPUSER> M_SOB_APPUSER { get; set; }
        public DbSet<M_SOB_APPUSER_REFRESH_TOKEN> M_SOB_APPUSER_REFRESH_TOKEN { get; set; }


        //ITEM GROUP
        public DbSet<M_SOB_ITEM_GROUP> M_SOB_ITEM_GROUP { get; set; }

        //Ayoconnect
        public DbSet<AyoConnectConfig> AyoConnect_Konfigurasi { get; set; }
        public DbSet<AyoConnectLog> AyoConnect_Log { get; set; }

        //worker Model
        public DbSet<M_SOB_WORKER_LOG> M_SOB_WORKER_LOG { get; set; }


        //VW_M_SOB_TNC_AND_PRIVACY
        public DbSet<VW_M_SOB_TNC_AND_PRIVACY> VW_M_SOB_TNC_AND_PRIVACY { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Mapping persis ke nama tabel di SQL Server
            //customer
            modelBuilder.Entity<M_SOB_CUST>().ToTable("M_SOB_CUST", schema: "dbo");
            modelBuilder.Entity<M_SOB_CUST_OTP>().ToTable("M_SOB_CUST_OTP", schema: "dbo");
            modelBuilder.Entity<M_SOB_CUST_REFRESH_TOKEN>().ToTable("M_SOB_CUST_REFRESH_TOKEN", schema: "dbo");
            modelBuilder.Entity<M_SOB_DELETE_CUST>().ToTable("M_SOB_DELETE_CUST", schema: "dbo");
            modelBuilder.Entity<M_SOB_DELETE_CUST_OTP>().ToTable("M_SOB_DELETE_CUST_OTP", schema: "dbo");
            modelBuilder.Entity<M_SOB_DEVICE_TOKEN>().ToTable("M_SOB_DEVICE_TOKEN", schema: "dbo");


            //voucher
            modelBuilder.Entity<M_SOB_VOUCHER>().ToTable("M_SOB_VOUCHER", schema: "dbo");
            // Mapping hasil SP (no-key, no-view)
            modelBuilder.Entity(typeof(SP_SOB_INS_TRANSACTION_HIST)).HasNoKey().ToView(null);
            modelBuilder.Entity<SP_SOB_INS_TRANSACTION_HIST>().Property(p => p.Keterangan).HasColumnName("Keterangan");

            //point
            modelBuilder.Entity<M_SOB_POINT>().ToTable("M_SOB_POINT", schema: "dbo");
            modelBuilder.Entity<T_SOB_HIST_TRANSACTION>().ToTable("T_SOB_HIST_TRANSACTION", schema: "dbo");

            // Mapping hasil SP (no-key, no-view)
            modelBuilder.Entity<SP_SOB_CEK_POINT_CUSTOMER>().HasNoKey().ToView(null);
            modelBuilder.Entity<SP_SOB_CEK_POINT_CUSTOMER>().Property(p => p.ID_CUST).HasColumnName("ID_CUST");
            modelBuilder.Entity<SP_SOB_CEK_POINT_CUSTOMER>().Property(p => p.NAMA).HasColumnName("NAMA");
            modelBuilder.Entity<SP_SOB_CEK_POINT_CUSTOMER>().Property(p => p.Point).HasColumnName("Point");
            modelBuilder.Entity<VW_M_SOB_POINT_ACTIVE>()
            .HasNoKey()
            .ToView("VW_M_SOB_POINT_ACTIVE", schema: "dbo"); // map ke VIEW
            
            modelBuilder.Entity<TransactionOutResultDto>()
                .HasNoKey()
                .ToView(null); // tidak terkait table/view fisik

            // (sebenarnya sudah di-attribute [Column], ini hanya mempertegas)
            modelBuilder.Entity<TransactionOutResultDto>().Property(p => p.Keterangan).HasColumnName("keterangan");
            modelBuilder.Entity<TransactionOutResultDto>().Property(p => p.DocNo).HasColumnName("DOC_NO");
            modelBuilder.Entity<T_SOB_TRANSACTION_OUT>().ToTable("T_SOB_TRANSACTION_OUT", schema: "dbo");

            //katalog
            modelBuilder.Entity<M_SOB_KATALOG>().ToTable("M_SOB_KATALOG", schema: "dbo");

            //IMAGES
            modelBuilder.Entity<M_SOB_IMAGES>().ToTable("M_SOB_IMAGES", schema: "dbo");

            //katalog
            modelBuilder.Entity<M_SOB_TERM_AND_CONDITIONS>().ToTable("M_SOB_TERM_AND_CONDITIONS", schema: "dbo");

            //Privacy
            modelBuilder.Entity<M_SOB_PRIVACY>().ToTable("M_SOB_PRIVACY", schema: "dbo");

            //FAQ
            modelBuilder.Entity<M_SOB_FAQ>().ToTable("M_SOB_FAQ", schema: "dbo");

            //ABOUTUS
            modelBuilder.Entity<M_SOB_ABOUT_US>().ToTable("M_SOB_ABOUT_US", schema: "dbo");

            //M_SOB_APPCONFIG
            modelBuilder.Entity<M_SOB_APPCONFIG>().ToTable("M_SOB_APPCONFIG", schema: "dbo");

            //APPUSER
            modelBuilder.Entity<M_SOB_APPUSER>().ToTable("M_SOB_APPUSER", schema: "dbo");
            modelBuilder.Entity<M_SOB_APPUSER_REFRESH_TOKEN>().ToTable("M_SOB_APPUSER_REFRESH_TOKEN", schema: "dbo");

            //M_SOB_ITEM_GROUP
            modelBuilder.Entity<M_SOB_ITEM_GROUP>().ToTable("M_SOB_ITEM_GROUP", schema: "dbo");

            //M_SOB_AYOCONNECT
            modelBuilder.Entity<AyoConnectConfig>()
                .HasKey(x => x.id_key); // ✅ tetapkan primary key manual

            //worker schema
            modelBuilder.Entity<M_SOB_WORKER_LOG>().ToTable("M_SOB_WORKER_LOG", schema: "dbo");

            // VIEW: VW_M_SOB_TNC_AND_PRIVACY
            modelBuilder.Entity<VW_M_SOB_TNC_AND_PRIVACY>()
                .HasNoKey()
                .ToView("VW_M_SOB_TNC_AND_PRIVACY", schema: "dbo");


        }
    }
}
