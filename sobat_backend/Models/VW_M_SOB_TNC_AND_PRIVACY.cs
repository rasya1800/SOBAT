using Microsoft.EntityFrameworkCore;
using System;

namespace sobat_backend.Models
{
    [Keyless] // VIEW = read-only
    public class VW_M_SOB_TNC_AND_PRIVACY
    {
        public int ID_ { get; set; }                 // ID dari masing-masing tabel
        public int? NO_URUT { get; set; }            // urutan tampil
        public string? TITLE_TNC { get; set; }       // judul
        public string? DESC_TNC { get; set; }        // deskripsi
        public bool? ISACTIVE { get; set; }          // aktif / tidak
        public int? USERUPDATE { get; set; }         // ID user terakhir update
        public DateTime? LASTUPDATE { get; set; }    // waktu update
        public string? SOURCE_TYPE { get; set; }     // 'TNC' atau 'PRIVACY'
    }
}
