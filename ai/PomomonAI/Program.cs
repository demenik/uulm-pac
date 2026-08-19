using Microsoft.Extensions.DependencyInjection;
using PomomonAI.Configuration;
using PomomonAI.Core;
using PomomonAI.Network;
using PomomonAI.Tools;
using PomomonShared.Models;

Log.Info("Starting Pomomon Arena Champions - AI Client...");
MessageExtensions.Role = NetworkRole.Client;

var config = ArgumentParser.Parse(args);

if (!config.Validate(out string errorMessage))
{
    Log.Error(errorMessage);
    Environment.Exit(1);
    return;
}

Log.Info($"[CONFIG] SERVER_URL: {config.ServerUrl}");
Log.Info($"[CONFIG] NAME: {config.Name}");
Log.Info($"[CONFIG] COMPLEXITY_FACTOR: {config.ComplexityFactor}");

if (!string.IsNullOrWhiteSpace(config.Benchmark))
{
    await BenchmarkRunner.RunAsync(config.Benchmark);
    return;
}

if (!string.IsNullOrWhiteSpace(config.Arena))
{
    await ArenaRunner.RunAsync(config);
    return;
}

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (s, e) =>
{
    Log.Info("\n[System] Terminating AI Client...");
    e.Cancel = true;
    cts.Cancel();
};

var services = new ServiceCollection();
services.AddSingleton(config);
services.AddSingleton<ServerConnectionService>();
services.AddSingleton<GameStatisticsTracker>();
services.AddSingleton<SessionManager>();

var serviceProvider = services.BuildServiceProvider();

var sessionManager = serviceProvider.GetRequiredService<SessionManager>();
await sessionManager.RunAsync(cts.Token);

