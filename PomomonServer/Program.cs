using System.Net.WebSockets;
using System.Text;
using PomomonServer.Models;
using PomomonServer.Services;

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

            // Accept the WebSocket connection
            using var webSocket = await context.WebSockets.AcceptWebSocketAsync();

            // Extract the role from the query parameter
            var roleString = context.Request.Query["role"].ToString();
            PlayerRole role = PlayerRole.SPECTATOR; // Default
            if (Enum.TryParse<PlayerRole>(roleString, true, out var parsedRole))
            {
                role = parsedRole;
            }
            else if (roleString.ToLower() == "spieler") // Handling German term if needed
            {
                role = PlayerRole.PLAYER;
            }
            else if (roleString.ToLower() == "zuschauer") // Handling German term if needed
            {
                role = PlayerRole.SPECTATOR;
            }
            else if (roleString.ToLower() == "ki") // Handling German term if needed
            {
                role = PlayerRole.AI;
            }

            // Add the new connection to the handler
            string? connectionId = await webSocketHandler.AddConnectionAsync(webSocket, role);

            if (connectionId != null)
            {
                // Hand over further processing to the handler
                await webSocketHandler.HandleWebSocketAsync(connectionId, webSocket);
            }
            else
            {
                // If the connection was rejected (e.g. too many players), we should close it
                if (webSocket.State == WebSocketState.Open)
                {
                    await webSocket.CloseAsync(
                        WebSocketCloseStatus.PolicyViolation,
                        "Max players reached",
                        CancellationToken.None
                    );
                }
            }
        }
        else
        {
            // Reject non-WebSocket requests at the /ws endpoint
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
    }
);

app.Run();
