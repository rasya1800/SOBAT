// Models/VwSobPointActive.cs
using Microsoft.EntityFrameworkCore;
using System;

namespace sobat_backend.Models
{
    [Keyless] // VIEW = read-only
    public class VW_M_SOB_POINT_ACTIVE
    {
        public int ID_ { get; set; }             // int, not null
        public int POINT { get; set; }           // int, not null
        public string CODE_ { get; set; }        // varchar(50), null
        public string TYPE_ { get; set; }        // varchar(20), null
        public int NILAI_POINT { get; set; }     // int, not null  ✅ (bukan decimal?)
        public string HADIAH { get; set; }       // varchar(250), null
        public bool? STATUS { get; set; }        // bit, null      ✅
        public bool? STATUS_API { get; set; }    // bit, null      ✅
        public int? USERUPDATE { get; set; }     // int, null
        public DateTime? LASTUPDATE { get; set; }// datetime, null
        public int? DISPLAY_POINT { get; set; }     // int, not null  ✅ (bukan decimal?)
        public string CEK_TERPAKAI { get; set; } // varchar(10), not null
    }
}
