using PomomonAI.Configuration;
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

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (s, e) =>
{
    Log.Info("\n[System] Terminating AI Client...");
    e.Cancel = true;
    cts.Cancel();
};

var service = new ServerConnectionService(config);
await service.RunAsync(cts.Token);
