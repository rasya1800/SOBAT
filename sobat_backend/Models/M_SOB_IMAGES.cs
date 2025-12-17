// Models/M_SOB_IMAGES.cs

using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace sobat_backend.Models
{
    public class M_SOB_IMAGES
    {
        [Key]
        public int ID_ { get; set; }
        public byte[]? IMAGES { get; set; }              // varbinary(max)
        public string? TITLE_IMAGE { get; set; }
        public string? DESC_IMAGE { get; set; }
        public string? TYPE_ { get; set; }               // mis: "banner", "promo"
        public DateTime? START_DATE { get; set; }
        public DateTime? END_DATE { get; set; }
        public int? USERUPDATE { get; set; }
        public DateTime? LASTUPDATE { get; set; }
        public int? NO_URUT{ get; set; }

    }
}
