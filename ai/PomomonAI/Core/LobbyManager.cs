using PomomonAI.Configuration;
using PomomonAI.Network;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

/// <summary>
/// A manager that handles the lobby state and logic.
/// </summary>
public class LobbyManager
{
    private readonly AIConfig _config;
    private readonly ServerConnectionService _network;
    private readonly ClientState _state;
    private readonly Random _random;

    private bool _hasChosenCharacter;
    private bool _hasSentReady;

    /// <summary>
    /// Initializes a new instance of the <see cref="LobbyManager"/> class.
    /// </summary>
    /// <param name="config">The AI configuration.</param>
    /// <param name="networkService">The network service.</param>
    /// <param name="clientState">The client state.</param>
    public LobbyManager(AIConfig config, ServerConnectionService networkService, ClientState clientState)
    {
        _config = config;
        _network = networkService;
        _state = clientState;
        _random = new Random();
    }

    /// <summary>
    /// Resets the lobby manager state.
    /// </summary>
    public void Reset()
    {
        _hasChosenCharacter = false;
        _hasSentReady = false;
    }

    /// <summary>
    /// Handles incoming messages when the client is in the lobby state.
    /// </summary>
    public async Task HandleMessageAsync(MessageType type, object payload)
    {
        if (type == MessageType.ERROR && payload is ErrorData errorData)
        {
            Log.Error($"[Lobby] Received server error: {errorData.Code} - {errorData.Reason}");
            _hasChosenCharacter = false;
        }
        else if (type == MessageType.PLAYER_INFO && payload is PlayerInfoData playerInfo)
        {
            await HandlePlayerInfoAsync(playerInfo);
        }
    }

    private async Task HandlePlayerInfoAsync(PlayerInfoData playerInfo)
    {
        _state.Players = playerInfo.Players;
        var myPlayer = playerInfo.Players.FirstOrDefault(p => p.PlayerId == _state.PlayerId);

        if (myPlayer == null)
        {
            Log.Error("[Lobby] Could not find this AI in the player list.");
            return;
        }

        if (myPlayer.Character != CharacterType.NONE)
        {
            if (!_hasChosenCharacter)
            {
                _hasChosenCharacter = true;
                Log.Info($"[Lobby] Successfully chose character: {myPlayer.Character}");
            }

            if (!myPlayer.Ready && !_hasSentReady)
            {
                _hasSentReady = true;
                Log.Debug("[Lobby] Sending READY status...");
                await _network.SendMessageAsync(new ReadyData { Ready = true });
            }
            return;
        }

        var usedCharacters = playerInfo.Players
            .Where(p => p.Character != CharacterType.NONE)
            .Select(p => p.Character)
            .ToHashSet();

        var availableCharacters = Enum.GetValues<CharacterType>()
            .Where(c => c != CharacterType.NONE && !usedCharacters.Contains(c))
            .ToList();

        if (availableCharacters.Count == 0)
        {
            Log.Error("[Lobby] No available characters to choose from!");
            return;
        }

        var chosenCharacter = availableCharacters[_random.Next(availableCharacters.Count)];

        Log.Info($"[Lobby] Selecting character: {chosenCharacter}");

        await _network.SendMessageAsync(new CharacterChosenData
        {
            Character = chosenCharacter
        });
    }
}
