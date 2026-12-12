namespace Lumora.Infrastructure.Email
{
    /// <summary>
    /// Brevo transactional email configuration bound from the "EmailSettings" section.
    /// Keep ApiKey in dotnet user-secrets or environment variables, never in source control.
    /// </summary>
    public sealed class EmailSettings
    {
        public const string SectionName = "EmailSettings";

        public string ApiKey { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = "Lumora Learning Platform";
        public string AppBaseUrl { get; set; } = "http://localhost:5000";
    }
}
