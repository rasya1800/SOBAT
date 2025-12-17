// Dtos/ProfileDtos.cs
using System;

namespace sobat_backend.Dtos
{
    public class ProfileResponseDto
    {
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
        public bool? ISACTIVE { get; set; }
        public int? USERUPDATE { get; set; }
        public DateTime? LASTUPDATE { get; set; }
    }

    // Field opsional: hanya yang dikirim yang di-update (partial update via PUT)
    public class ProfileUpdateRequestDto
    {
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

        public bool? ISACTIVE { get; set; }      // optional; kalau tidak ingin diubah, kirim null
        public int? USERUPDATE { get; set; }     // id user yang update (opsional)
    }

    public class ProfileApiResponse
    {
        public bool Success { get; set; }
        public string Code { get; set; } = "";
        public string Message { get; set; } = "";
        public object? Data { get; set; }
    }
}
