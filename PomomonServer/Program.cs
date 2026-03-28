using System.Net.WebSockets;
using System.Text;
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

            // Add the new connection to the handler
            string connectionId = webSocketHandler.AddConnection(webSocket);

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
