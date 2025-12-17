// Helpers/ImageHelpers.cs
using System;

namespace sobat_backend.Helpers
{
    public static class ImageHelpers
    {
        public static byte[]? ParseBase64ToBytes(string? base64)
        {
            if (string.IsNullOrWhiteSpace(base64)) return null;

            // dukung data URI: "data:image/png;base64,xxxx"
            var comma = base64.IndexOf(',');
            var clean = comma >= 0 ? base64.Substring(comma + 1) : base64;

            try
            {
                return Convert.FromBase64String(clean);
            }
            catch
            {
                return null;
            }
        }
    }
}
