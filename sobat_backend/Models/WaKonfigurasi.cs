using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sobat_backend.Models
{
    [Table("konfigurasi")]
    public class WaKonfigurasi
    {
        [Key]
        [Column("ID")]
        public string Id { get; set; } = string.Empty;

        [Column("token")]
        public string? Token { get; set; }

        [Column("channel_id")]
        public string? ChannelId { get; set; }

        [Column("expired_token")]
        public DateTime? ExpiredToken { get; set; }

        [Column("client_id")]
        public string? ClientId { get; set; }

        [Column("client_secret")]
        public string? ClientSecret { get; set; }

        [Column("username")]
        public string? Username { get; set; }

        [Column("password")]
        public string? Password { get; set; }

        [Column("refresh_token")]
        public string? RefreshToken { get; set; }
    }
}
