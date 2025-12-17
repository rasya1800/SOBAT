public class WA_Config
{
    public int Id { get; set; }
    public string ChannelIntegrationId { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public DateTime? ExpiredAt { get; set; }
    public bool IsExpired { get; set; }
}

public class WA_Template
{
    public int Id { get; set; }
    public string TemplateCode { get; set; } = "";
    public int ParamCount { get; set; }
    public bool HasCopyButton { get; set; }
}
