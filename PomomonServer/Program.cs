using System.Net.WebSockets;
using System.Text;
using PomomonServer.Models;
using PomomonServer.Network;
using PomomonServer.Services;

if (args.Contains("--generate-schemas"))
{
    PomomonServer.Tools.SchemaGenerator.GenerateAll();
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

builder.Services.AddSingleton<SessionManager>();
builder.Services.AddSingleton<ConnectionHandshakeService>();

builder.Services.AddSingleton<BoardConfigService>();
builder.Services.AddSingleton<MatchConfigService>();

var app = builder.Build();

PomomonServer.Tools.Log.Initialize(app.Services.GetRequiredService<ILoggerFactory>());

using (var scope = app.Services.CreateScope())
{
    var boardService = scope.ServiceProvider.GetRequiredService<BoardConfigService>();
    var matchService = scope.ServiceProvider.GetRequiredService<MatchConfigService>();

    if (app.Environment.IsEnvironment("Testing"))
    {
        boardService.LoadBoardConfigFromJson(BoardConfig.Default.ToJson());
        matchService.LoadMatchConfigFromJson(MatchConfig.Default.ToJson());
    }
    else if (app.Environment.IsDevelopment())
    {
        string configBasePath = Path.GetFullPath(
            Path.Combine(app.Environment.ContentRootPath, "../config")
        );
        boardService.LoadFromDirectory(Path.Combine(configBasePath, "board"));
        matchService.LoadFromDirectory(Path.Combine(configBasePath, "match"));
    }
    else
    {
        string configBasePath = "/config";
        boardService.LoadFromDirectory(Path.Combine(configBasePath, "board"));
        matchService.LoadFromDirectory(Path.Combine(configBasePath, "match"));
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

app.Run();
