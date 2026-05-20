namespace WebApp.Services;

public class ApiOptions
{
    public string GatewayBaseUrl { get; set; } = "https://localhost:5001";
    public string NotificationHubUrl { get; set; } = "http://localhost:5004/hubs/notifications";
}
