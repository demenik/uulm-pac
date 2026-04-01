using System.Net.WebSockets;
using System.Text;
using PomomonServer.Network;
using PomomonServer.Services;

var builder = WebApplication.CreateBuilder(args);

builder
    .Configuration.AddJsonFile("/config/board.json", optional: true, reloadOnChange: true)
    .AddJsonFile("/config/match.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services.AddSingleton<SessionManager>();
builder.Services.AddSingleton<ConnectionHandshakeService>();

builder.Services.AddSingleton<BoardConfigService>();
builder.Services.AddSingleton<MatchConfigService>();

var app = builder.Build();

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
