namespace sobat_backend.Dtos
{
    public record AppConfigDto(
        string platform,
        string packageName,
        string latestVersion,
        int    versioncode,
        string updateType,
        string updateUrl,
        string? message,
        string? hashChecksum,
        string decision // force | optional | none
    );
}
