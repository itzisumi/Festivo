using System.Text.Json;

namespace WebApp.Services;

public abstract class ACaller
{
    protected HttpClient client;
    protected string baseAddress;
    
    public ACaller(string baseAddress)
    {
        this.baseAddress=baseAddress;
        client = new HttpClient();
    }
    
    protected HttpRequestMessage CreateRequest(string route,HttpMethod method,HttpContent? content = null)
    {
        var requestUri = new Uri(baseAddress + route);
        var request = new HttpRequestMessage
        {
            Method = method,
            RequestUri = requestUri,
            Headers =
            {
                { "accept", "application/json" },
            },
            Content = content
        };
        return request;
    }

    protected async Task SendRequest(HttpRequestMessage requestMessage)
    {
        var response = await client.SendAsync(requestMessage);
        if (response.IsSuccessStatusCode)
        {
            return;
        }
        string errorDetails = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"Error: {response.StatusCode}, Details: {errorDetails}");
        throw new Exception(response.StatusCode.ToString());
    }

    protected async Task<T?> SendRequest<T>(HttpRequestMessage requestMessage)
    {
        var response= await client.SendAsync(requestMessage);
        if (response.IsSuccessStatusCode)
        {
            Console.WriteLine(await response.Content.ReadAsStringAsync());
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    IncludeFields = true,
                };
                T? result = JsonSerializer.Deserialize<T>(await response.Content.ReadAsStringAsync(),options);
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return default;
            }
        }
        throw new Exception(response.StatusCode.ToString()); 
    }
}
