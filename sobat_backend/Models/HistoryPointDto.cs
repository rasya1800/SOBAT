using Microsoft.EntityFrameworkCore;

[Keyless]
public record HistPointDto(
    int Id,
    int Poin,
    string? Direction,
    string? Keterangan,
    string? StatusPPOB,
    DateTime? Tanggal
);
