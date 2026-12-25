namespace InternDashBoard.Api.Features.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; }

    public string FromName { get; set; } =
        "KFMC Intern Dashboard";

    public string FromAddress { get; set; } = "";

    public string DashboardBaseUrl { get; set; } =
        "http://localhost:5173";

    public string ApiBaseUrl { get; set; } =
        "http://localhost:5275";

    public SmtpOptions Smtp { get; set; } = new();
}
public sealed class SmtpOptions
{
    public string Host { get; set; } = "";

    public int Port { get; set; } = 587;

    // StartTls, StartTlsWhenAvailable,
    // SslOnConnect or None.
    public string Security { get; set; } =
        "StartTls";

    public string Username { get; set; } = "";

    public string Password { get; set; } = "";
}