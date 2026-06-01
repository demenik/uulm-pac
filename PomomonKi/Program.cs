using System;

Console.WriteLine("Starting Pomomon Arena Champions - KI Client...");

var serverUrl = Environment.GetEnvironmentVariable("SERVER_URL");
Console.WriteLine($"Target Server URL: {serverUrl ?? "Not set (using default ws://localhost:1992)"}");
