// Controllers/ProfileController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Models;
using sobat_backend.Helpers;  // ✅ tambahkan untuk akses Encryptor
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize] // wajib Bearer token
    public class ProfileController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ProfileController(AppDbContext db) => _db = db;

        // =====================================================
        // GET api/profile/{id}
        // =====================================================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var x = await _db.M_SOB_CUST.AsNoTracking()
                        .FirstOrDefaultAsync(c => c.ID_CUST == id);

            if (x == null)
            {
                return Ok(new ApiResponse
                {
                    Success = false,
                    Code = "PROFILE_NOT_FOUND",
                    Message = "Customer tidak ditemukan."
                });
            }

            // ✅ Jika CONTENT_ENCRYPT ada, maka gunakan hasil dekripsi
            if (!string.IsNullOrEmpty(x.CONTENT_ENCRYPT))
            {
                try
                {
                    var decryptedJson = Encryptor.Decrypt(x.CONTENT_ENCRYPT);
                    var decrypted = JsonSerializer.Deserialize<ProfileResponseDto>(decryptedJson);

                    return Ok(new ApiResponse
                    {
                        Success = true,
                        Code = "PROFILE_OK",
                        Message = "Profil berhasil didekripsi.",
                        Data = decrypted
                    });
                }
                catch
                {
                    // fallback jika decrypt gagal
                    // (mungkin data terenkripsi dengan key lama)
                }
            }

            // ✅ fallback: data plaintext biasa
            var dto = new ProfileResponseDto
            {
                ID_CUST = x.ID_CUST,
                ID_CUST_OTP = x.ID_CUST_OTP,
                NAMA = x.NAMA,
                PROFESI = x.PROFESI,
                EMAIL = x.EMAIL,
                JENIS_KELAMIN = x.JENIS_KELAMIN,
                TEMPAT_LAHIR = x.TEMPAT_LAHIR,
                TANGGAL_LAHIR = x.TANGGAL_LAHIR,
                ALAMAT_DOMISILI = x.ALAMAT_DOMISILI,
                PROVINSI = x.PROVINSI,
                KOTA = x.KOTA,
                KECAMATAN = x.KECAMATAN,
                KELURAHAN = x.KELURAHAN,
                KODE_POS = x.KODE_POS,
                ISACTIVE = x.ISACTIVE,
                USERUPDATE = x.USERUPDATE,
                LASTUPDATE = x.LASTUPDATE
            };

            return Ok(new ApiResponse
            {
                Success = true,
                Code = "PROFILE_OK",
                Message = "OK",
                Data = dto
            });
        }

        // =====================================================
        // PUT api/profile/{id}
        // =====================================================
        //[HttpPut("{id:int}")]
        //public async Task<IActionResult> Update(int id, [FromBody] ProfileUpdateRequestDto dto)
        //{
        //    var x = await _db.M_SOB_CUST.FirstOrDefaultAsync(c => c.ID_CUST == id);
        //    if (x == null)
        //    {
        //        return Ok(new ApiResponse
        //        {
        //            Success = false,
        //            Code = "PROFILE_NOT_FOUND",
        //            Message = "Customer tidak ditemukan."
        //        });
        //    }

        //    // Validasi ringan
        //    if (!string.IsNullOrWhiteSpace(dto.EMAIL) && !dto.EMAIL!.Contains("@"))
        //    {
        //        return Ok(new ApiResponse
        //        {
        //            Success = false,
        //            Code = "EMAIL_INVALID",
        //            Message = "Format email tidak valid."
        //        });
        //    }

        //    // Terapkan nilai yang dikirim saja
        //    if (dto.NAMA != null) x.NAMA = dto.NAMA?.Trim();
        //    if (dto.PROFESI != null) x.PROFESI = dto.PROFESI?.Trim();
        //    if (dto.EMAIL != null) x.EMAIL = dto.EMAIL?.Trim();
        //    if (dto.JENIS_KELAMIN != null) x.JENIS_KELAMIN = dto.JENIS_KELAMIN?.Trim();
        //    if (dto.TEMPAT_LAHIR != null) x.TEMPAT_LAHIR = dto.TEMPAT_LAHIR?.Trim();
        //    if (dto.TANGGAL_LAHIR.HasValue) x.TANGGAL_LAHIR = dto.TANGGAL_LAHIR;
        //    if (dto.ALAMAT_DOMISILI != null) x.ALAMAT_DOMISILI = dto.ALAMAT_DOMISILI?.Trim();
        //    if (dto.PROVINSI != null) x.PROVINSI = dto.PROVINSI?.Trim();
        //    if (dto.KOTA != null) x.KOTA = dto.KOTA?.Trim();
        //    if (dto.KECAMATAN != null) x.KECAMATAN = dto.KECAMATAN?.Trim();
        //    if (dto.KELURAHAN != null) x.KELURAHAN = dto.KELURAHAN?.Trim();
        //    if (dto.KODE_POS != null) x.KODE_POS = dto.KODE_POS?.Trim();

        //    if (dto.ISACTIVE.HasValue) x.ISACTIVE = dto.ISACTIVE.Value;

        //    x.USERUPDATE = dto.USERUPDATE ?? x.USERUPDATE;
        //    x.LASTUPDATE = DateTime.UtcNow;

        //    // ✅ Setelah update, simpan versi terenkripsi juga
        //    var profileData = new
        //    {
        //        x.ID_CUST,
        //        x.ID_CUST_OTP,
        //        x.NAMA,
        //        x.EMAIL,
        //        x.PROFESI,
        //        x.JENIS_KELAMIN,
        //        x.TEMPAT_LAHIR,
        //        x.TANGGAL_LAHIR,
        //        x.ALAMAT_DOMISILI,
        //        x.PROVINSI,
        //        x.KOTA,
        //        x.KECAMATAN,
        //        x.KELURAHAN,
        //        x.KODE_POS,
        //        x.ISACTIVE,
        //        x.USERUPDATE,
        //        x.LASTUPDATE
        //    };

        //    x.CONTENT_ENCRYPT = Encryptor.Encrypt(JsonSerializer.Serialize(profileData));

        //    await _db.SaveChangesAsync();

        //    return Ok(new ApiResponse
        //    {
        //        Success = true,
        //        Code = "PROFILE_UPDATED",
        //        Message = "Profil berhasil diperbarui dan terenkripsi.",
        //        Data = new { id = x.ID_CUST }
        //    });
        //}

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ProfileUpdateRequestDto dto)
        {
            var x = await _db.M_SOB_CUST.FirstOrDefaultAsync(c => c.ID_CUST == id);
            if (x == null)
            {
                return Ok(new ApiResponse
                {
                    Success = false,
                    Code = "PROFILE_NOT_FOUND",
                    Message = "Customer tidak ditemukan."
                });
            }

            // ✅ 1. DECRYPT dulu content lama kalau ada
            ProfileResponseDto? decrypted = null;
            if (!string.IsNullOrWhiteSpace(x.CONTENT_ENCRYPT))
            {
                try
                {
                    var json = Encryptor.Decrypt(x.CONTENT_ENCRYPT);
                    decrypted = JsonSerializer.Deserialize<ProfileResponseDto>(json);
                }
                catch
                {
                    // gagal decrypt → abaikan, akan rebuild dari field plaintext
                }
            }

            // ✅ 2. Kalau belum ada data lama, buat objek dasar dari kolom plaintext
            decrypted ??= new ProfileResponseDto
            {
                ID_CUST = x.ID_CUST,
                ID_CUST_OTP = x.ID_CUST_OTP,
                NAMA = x.NAMA,
                PROFESI = x.PROFESI,
                EMAIL = x.EMAIL,
                JENIS_KELAMIN = x.JENIS_KELAMIN,
                TEMPAT_LAHIR = x.TEMPAT_LAHIR,
                TANGGAL_LAHIR = x.TANGGAL_LAHIR,
                ALAMAT_DOMISILI = x.ALAMAT_DOMISILI,
                PROVINSI = x.PROVINSI,
                KOTA = x.KOTA,
                KECAMATAN = x.KECAMATAN,
                KELURAHAN = x.KELURAHAN,
                KODE_POS = x.KODE_POS,
                ISACTIVE = x.ISACTIVE,
                USERUPDATE = x.USERUPDATE,
                LASTUPDATE = x.LASTUPDATE
            };

            // ✅ 3. Update hanya field yang dikirim (patch dari dto)
            if (dto.NAMA != null) decrypted.NAMA = dto.NAMA.Trim();
            if (dto.PROFESI != null) decrypted.PROFESI = dto.PROFESI.Trim();
            if (dto.EMAIL != null) decrypted.EMAIL = dto.EMAIL.Trim();
            if (dto.JENIS_KELAMIN != null) decrypted.JENIS_KELAMIN = dto.JENIS_KELAMIN.Trim();
            if (dto.TEMPAT_LAHIR != null) decrypted.TEMPAT_LAHIR = dto.TEMPAT_LAHIR.Trim();
            if (dto.TANGGAL_LAHIR.HasValue) decrypted.TANGGAL_LAHIR = dto.TANGGAL_LAHIR;
            if (dto.ALAMAT_DOMISILI != null) decrypted.ALAMAT_DOMISILI = dto.ALAMAT_DOMISILI.Trim();
            if (dto.PROVINSI != null) decrypted.PROVINSI = dto.PROVINSI.Trim();
            if (dto.KOTA != null) decrypted.KOTA = dto.KOTA.Trim();
            if (dto.KECAMATAN != null) decrypted.KECAMATAN = dto.KECAMATAN.Trim();
            if (dto.KELURAHAN != null) decrypted.KELURAHAN = dto.KELURAHAN.Trim();
            if (dto.KODE_POS != null) decrypted.KODE_POS = dto.KODE_POS.Trim();
            if (dto.ISACTIVE.HasValue) decrypted.ISACTIVE = dto.ISACTIVE;
            decrypted.USERUPDATE = dto.USERUPDATE ?? decrypted.USERUPDATE;
            decrypted.LASTUPDATE = DateTime.UtcNow;

            // ✅ 4. Encrypt ulang hasil final
            var updatedJson = JsonSerializer.Serialize(decrypted);
            x.CONTENT_ENCRYPT = Encryptor.Encrypt(updatedJson);

            // ✅ 5. (opsional) sinkronkan juga field plaintext ke kolom tabel
            //x.NAMA = decrypted.NAMA;
            //x.EMAIL = decrypted.EMAIL;
            //x.PROFESI = decrypted.PROFESI;
            //x.JENIS_KELAMIN = decrypted.JENIS_KELAMIN;
            //x.TEMPAT_LAHIR = decrypted.TEMPAT_LAHIR;
            //x.TANGGAL_LAHIR = decrypted.TANGGAL_LAHIR;
            //x.ALAMAT_DOMISILI = decrypted.ALAMAT_DOMISILI;
            //x.PROVINSI = decrypted.PROVINSI;
            //x.KOTA = decrypted.KOTA;
            //x.KECAMATAN = decrypted.KECAMATAN;
            //x.KELURAHAN = decrypted.KELURAHAN;
            //x.KODE_POS = decrypted.KODE_POS;
            //x.ISACTIVE = decrypted.ISACTIVE;
            //x.USERUPDATE = decrypted.USERUPDATE;
            //x.LASTUPDATE = decrypted.LASTUPDATE;

            await _db.SaveChangesAsync();

            return Ok(new ApiResponse
            {
                Success = true,
                Code = "PROFILE_UPDATED",
                Message = "Profil berhasil didekripsi, diperbarui, dan terenkripsi ulang.",
                Data = new { id = x.ID_CUST }
            });
        }

    }
}
