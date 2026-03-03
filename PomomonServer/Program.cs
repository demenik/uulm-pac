var builder = WebApplication.CreateBuilder(args);

builder
    .Configuration.AddJsonFile("/config/board.json", optional: true, reloadOnChange: true)
    .AddJsonFile("/config/match.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();
