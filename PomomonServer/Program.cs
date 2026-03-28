using System.Net.WebSockets;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder
    .Configuration.AddJsonFile("/config/board.json", optional: true, reloadOnChange: true)
    .AddJsonFile("/config/match.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// Register the WebSocketHandler as a singleton for the entire application
builder.Services.AddSingleton<WebSocketHandler>();

var app = builder.Build();

// Enable WebSocket middleware
app.UseWebSockets();

// Define the WebSocket endpoint
app.Map(
    "/ws",
    async context =>
    {
        // Check if the incoming request is a WebSocket request
        if (context.WebSockets.IsWebSocketRequest)
        {
            var webSocketHandler = context.RequestServices.GetRequiredService<WebSocketHandler>();

            // Read the role from query parameters
            var roleStr = context.Request.Query["role"].ToString().ToLower();
            ClientRole role = roleStr switch
            {
                "player" or "spieler" => ClientRole.Player,
                "ai" or "ki" => ClientRole.AI,
                "spectator" or "zuschauer" => ClientRole.Spectator,
                _ => ClientRole.Spectator
            };

            // Accept the WebSocket connection
            using var webSocket = await context.WebSockets.AcceptWebSocketAsync();

            // Add the new connection to the handler
            string? connectionId = await webSocketHandler.AddConnectionAsync(webSocket, role);

            if (connectionId == null)
            {
                await webSocket.CloseAsync(
                    WebSocketCloseStatus.PolicyViolation,
                    "Max players reached",
                    CancellationToken.None
                );
                return;
            }

            // Hand over further processing to the handler
            await webSocketHandler.HandleWebSocketAsync(connectionId, webSocket);
        }
        else
        {
            // Reject non-WebSocket requests at the /ws endpoint
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
    }
);

app.MapGet("/", () => "Hello World!");

app.Run();

public partial class Program { }
