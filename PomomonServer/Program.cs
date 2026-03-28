using System.Net.WebSockets;
using System.Text;
using PomomonServer.Services;

var builder = WebApplication.CreateBuilder(args);

builder
    .Configuration.AddJsonFile("/config/board.json", optional: true, reloadOnChange: true)
    .AddJsonFile("/config/match.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services.AddSingleton<WebSocketHandler>();

var app = builder.Build();

app.UseWebSockets();

app.Map(
    "/ws",
    async context =>
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            var webSocketHandler = context.RequestServices.GetRequiredService<WebSocketHandler>();

            using var webSocket = await context.WebSockets.AcceptWebSocketAsync();

            string connectionId = webSocketHandler.AddConnection(webSocket);

            await webSocketHandler.HandleWebSocketAsync(connectionId, webSocket);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
    }
);

app.MapGet("/", () => "Hello World!");

app.Run();
