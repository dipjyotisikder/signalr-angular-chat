using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using SignalR.Api.MessagingModule.Models;
using SignalR.Api.UserModule.Models;

namespace SignalR.UnitTests;

/// <summary>
/// Starts the real API in memory, with its own SQLite file.
/// </summary>
public sealed class ChatApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"signalr-tests-{Guid.NewGuid():N}.db");

    public async Task<string> SignInAsync(string fullName)
    {
        var response = await CreateClient().PostAsJsonAsync("/users", new { fullName, photoUrl = string.Empty });
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenModel>();
        return token!.AccessToken;
    }

    public HttpClient CreateClient(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public async Task<int> CreateConversationAsync(string accessToken, string title)
    {
        var response = await CreateClient(accessToken).PostAsJsonAsync("/messaging/conversations", new { title });
        response.EnsureSuccessStatusCode();

        var conversation = await response.Content.ReadFromJsonAsync<ConversationModel>();
        return conversation!.Id;
    }

    public async Task<HubConnection> ConnectAsync(string accessToken)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, "/signalR/applicationHub"), options =>
            {
                options.HttpMessageHandlerFactory = _ => Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
            })
            .Build();

        await connection.StartAsync();
        return connection;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SqLiteDb", $"Data Source={_databasePath};Pooling=False");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        File.Delete(_databasePath);
    }
}
