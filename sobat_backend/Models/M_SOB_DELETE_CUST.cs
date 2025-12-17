using System;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Models
{
    public class M_SOB_DELETE_CUST
    {
        [Key]
        public long DELETE_ID { get; set; }          // BIGINT IDENTITY PK

        // --- mirror kolom dari M_SOB_CUST ---
        public int ID_CUST { get; set; }
        public int? ID_CUST_OTP { get; set; }
        public string? NAMA { get; set; }
        public string? PROFESI { get; set; }
        public string? EMAIL { get; set; }
        public string? JENIS_KELAMIN { get; set; }
        public string? TEMPAT_LAHIR { get; set; }
        public DateTime? TANGGAL_LAHIR { get; set; }
        public string? ALAMAT_DOMISILI { get; set; }
        public string? PROVINSI { get; set; }
        public string? KOTA { get; set; }
        public string? KECAMATAN { get; set; }
        public string? KELURAHAN { get; set; }
        public string? KODE_POS { get; set; }
        public int? USERUPDATE { get; set; }
        public DateTime? LASTUPDATE { get; set; }
        public bool? ISACTIVE { get; set; }

        // --- kolom audit arsip ---
        public DateTime DELETED_AT { get; set; }     // default GETDATE() di DB
        public int? DELETED_BY { get; set; }
        public string? DELETE_REASON { get; set; }
    }
}
