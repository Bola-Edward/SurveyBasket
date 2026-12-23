namespace SurveyBasket.API.Settings;

public class EmailSettings
{
    [Required]
    public string Host { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; }

    [Required]
    [EmailAddress]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
