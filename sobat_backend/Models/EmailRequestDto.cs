public class EmailRequestDto
{
    public string Recipients { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty; // hanya isi email tanpa HTML
}
