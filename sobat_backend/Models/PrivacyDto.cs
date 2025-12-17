// Dtos/PrivacyDtos.cs
using System;

namespace sobat_backend.Dtos
{
    public class PrivacyCreateDto
    {
        public string? Title { get; set; }
        public string? Desc { get; set; }     // HTML boleh
        public bool IsActive { get; set; } = true;
        public int? NoUrut { get; set; }
        public int? UserUpdate { get; set; }
    }

    public class PrivacyUpdateDto
    {
        public string? Title { get; set; }
        public string? Desc { get; set; }
        public bool? IsActive { get; set; }
        public int? NoUrut { get; set; }
        public int? UserUpdate { get; set; }
    }

    public class PrivacyApiResponse
    {
        public bool Success { get; set; }
        public string Code { get; set; } = "OK";
        public string Message { get; set; } = "OK";
        public object? Data { get; set; }
    }
}
