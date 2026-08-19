using PomomonShared.Models;
using PomomonServer.Network;
using PomomonServer.Services;

if (args.Contains("--generate-schemas"))
{
    PomomonShared.Tools.SchemaGenerator.GenerateAll();
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

builder.Services.AddHttpClient<ChatService>();
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddSingleton<ConnectionHandshakeService>();

builder.Services.AddSingleton<ConfigService>();

var app = builder.Build();

PomomonServer.Tools.Log.Initialize(app.Services.GetRequiredService<ILoggerFactory>());

using (var scope = app.Services.CreateScope())
{
    var configService = scope.ServiceProvider.GetRequiredService<ConfigService>();

    if (app.Environment.IsEnvironment("Testing"))
    {
        // Load default configs for testing purposes
        var testBoardPath = Path.GetFullPath(
            Path.Combine(app.Environment.ContentRootPath, "../config/lobby1/board.json")
        );
        configService.LoadConfigPairFromJson(
            "lobby_test",
            File.ReadAllText(testBoardPath),
            MatchConfig.Default.ToJson()
        );
    }
    else
    {
        var configBasePath = Environment.GetEnvironmentVariable("CONFIG");

        if (string.IsNullOrEmpty(configBasePath))
        {
            if (app.Environment.IsDevelopment())
            {
                // Relative path for local 'dotnet run'
                configBasePath = Path.GetFullPath(
                    Path.Combine(app.Environment.ContentRootPath, "../config")
                );
            }
            else
            {
                configBasePath = "/config";
            }
        }

        configService.LoadConfigs(configBasePath);
    }
}

app.UseWebSockets();

app.Map(
    "/",
    async context =>
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            var handshakeService =
                context.RequestServices.GetRequiredService<ConnectionHandshakeService>();
            using var webSocket = await context.WebSockets.AcceptWebSocketAsync();

            await handshakeService.HandleNewConnectionAsync(webSocket);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
    }
);

var portStr = Environment.GetEnvironmentVariable("PORT");
if (!int.TryParse(portStr, out var port))
{
    port = 1992;
}

app.Run($"http://0.0.0.0:{port}");
