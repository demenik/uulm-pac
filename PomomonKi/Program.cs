using System;

Console.WriteLine("Starting Pomomon Arena Champions - KI Client...");

var serverUrl = Environment.GetEnvironmentVariable("SERVER_URL");
var name = Environment.GetEnvironmentVariable("NAME");
var complexityEnv = Environment.GetEnvironmentVariable("COMPLEXITY_FACTOR");

if (!int.TryParse(complexityEnv, out int complexityFactor) || complexityFactor < 1 || complexityFactor > 10)
{
    complexityFactor = 10; //default
}

Console.WriteLine($"[CONFIG] SERVER_URL: {serverUrl}");
Console.WriteLine($"[CONFIG] NAME: {name}");
Console.WriteLine($"[COMPLEXITY_FACTOR]: {complexityFactor}");


