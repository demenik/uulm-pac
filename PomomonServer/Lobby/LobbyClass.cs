using System.Collections.Concurrent;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Lobby;

/// <summary>
/// Represents the lobby state and behavior for a session. The lobby is responsible for
/// the logic behind each lobby.
/// </summary>
public class LobbyClass
{
    private readonly Session _session;
    private readonly ConcurrentDictionary<Guid, LobbyPlayer> _lobbyPlayers = new();
    private CancellationTokenSource? _timerCts;
    private long _timerStart;

    private readonly Random _random = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="LobbyClass"/> class and sets up event handlers for player join, leave, and reconnect events.
    /// </summary>
    public LobbyClass(Session session)
    {
        _session = session;

        // TODO unsubscribe after leaving lobby

        _session.OnPlayerJoined += HandlePlayerJoined;
        _session.OnPlayerLeft += HandlePlayerLeft;
        _session.OnPlayerReconnected += HandlePlayerReconnected;

        _session.OnPlayerMessage += PlayerSentMessage;
    }

    private async Task HandlePlayerJoined(ConnectedClient client)
    {
        _lobbyPlayers.TryAdd(client.PlayerId, new LobbyPlayer(client));
        ResetTimer();
        await BroadcastLobbyStateAsync();
    }

    private async Task HandlePlayerLeft(Guid playerId)
    {
        _lobbyPlayers.TryRemove(playerId, out _);
        ResetTimer();
        await BroadcastLobbyStateAsync();
    }

    private async Task HandlePlayerReconnected(ConnectedClient client)
    {
        if (_lobbyPlayers.TryGetValue(client.PlayerId, out var lobbyPlayer))
            lobbyPlayer.ReconnectClient(client);
        else
        {
            _lobbyPlayers.TryAdd(client.PlayerId, new LobbyPlayer(client));
            ResetTimer();
        }

        await BroadcastLobbyStateAsync();
    }

    private void ResetTimer()
    {
        _timerCts?.Cancel();
        _timerCts = null;
        _timerStart = 0;

        int playerCount = _lobbyPlayers.Values.Count(p =>
            p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI
        );

        if (playerCount >= 2)
        {
            StartTimer();
        }
    }

    private void StartTimer()
    {
        _timerCts = new CancellationTokenSource();
        _timerStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var token = _timerCts.Token;

        Task.Run(
            async () =>
            {
                try
                {
                    await Task.Delay(_session.MatchConfig.Durations.Lobby, token);
                    await OnTimerExpired();
                }
                catch (OperationCanceledException)
                {
                    // Timer was reset or cancelled
                }
            },
            token
        );
    }

    private async Task OnTimerExpired()
    {
        var participants = _lobbyPlayers
            .Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI)
            .ToList();

        var availableChars = Enum.GetValues<CharacterType>()
            .Where(c =>
                c != CharacterType.NONE && !_lobbyPlayers.Values.Any(p => p.SelectedCharacter == c)
            )
            .ToList();

        foreach (var player in participants)
        {
            player.IsReady = true;

            if (player.SelectedCharacter == CharacterType.NONE && availableChars.Count > 0)
            {
                var charIndex = _random.Next(availableChars.Count);
                player.SelectedCharacter = availableChars[charIndex];
                availableChars.RemoveAt(charIndex);
            }
        }

        await StartGameIfPossible();
    }

    private async Task StartGameIfPossible()
    {
        var readyPlayers = _lobbyPlayers.Values.Where(p =>
            p.IsReady && p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI
        );

        if (readyPlayers.Count() >= 2)
        {
            // TODO: new GameLogic(_session);

            _session.IsGameRunning = true;
            await _session.BroadcastMessage(new GameStartData());
        }
        else
        {
            await BroadcastLobbyStateAsync();
        }
    }

    /// <summary>
    /// Gives the lobby the ability to broadcast the current lobby state to all connected clients whenever a player joins, leaves,
    /// or reconnects through events.
    /// </summary>
    private async Task BroadcastLobbyStateAsync()
    {
        var lobbyState = new PlayerInfoData
        {
            TimerStart = _timerStart,
            SessionId = _session.Id,
            MaxPlayers = _session.BoardConfig.MaxPlayers,
            RoomId = Guid.Empty,
            ChatUrl = "0x7e.de",
            Players = _lobbyPlayers
                .Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI)
                .Select(p => new PlayerEntry
                {
                    PlayerId = p.Client.PlayerId,
                    Name = p.Client.Name,
                    Role = p.Client.Role,
                    Character = p.SelectedCharacter,
                    Ready = p.IsReady,
                })
                .ToList(),
            Spectators = _lobbyPlayers
                .Values.Where(p => p.Client.Role == PlayerRole.SPECTATOR)
                .Select(p => p.Client.Name)
                .ToList(),
            GameRunning = _session.IsGameRunning,
        };

        await _session.BroadcastMessage(lobbyState);
    }

    private async Task PlayerSentMessage(ConnectedClient client, object payload)
    {
        if (!_lobbyPlayers.TryGetValue(client.PlayerId, out var lobbyPlayer))
            return;

        switch (payload)
        {
            case CharacterChosenData data:
                await HandleCharacterChosen(lobbyPlayer, data);
                break;
            case ReadyData data:
                await HandleReady(lobbyPlayer, data);
                break;
            case LeaveSessionData data:
                await HandleLeaveSession(lobbyPlayer, data);
                break;
            default:
                await client.SendErrorAsync(
                    ErrorCode.FORBIDDEN_PHASE_ACTION,
                    "This message is not allowed at this time."
                );
                break;
        }
    }

    private async Task HandleCharacterChosen(LobbyPlayer player, CharacterChosenData data)
    {
        if (player.Client.Role == PlayerRole.SPECTATOR)
        {
            await player.Client.SendErrorAsync(ErrorCode.SPECTATORS_CANT_PICK_CHARACTERS, null);
            return;
        }

        if (player.IsReady)
        {
            await player.Client.SendErrorAsync(ErrorCode.PLAYER_ALREADY_READY, null);
            return;
        }

        if (data.Character != CharacterType.NONE)
        {
            if (player.SelectedCharacter == data.Character)
            {
                await player.Client.SendErrorAsync(ErrorCode.SELECTED_SAME_CHARACTER, null);
                return;
            }

            bool alreadyTaken = _lobbyPlayers.Values.Any(p =>
                p.Client.PlayerId != player.Client.PlayerId && p.SelectedCharacter == data.Character
            );
            if (alreadyTaken)
            {
                await player.Client.SendErrorAsync(ErrorCode.CHARACTER_NOT_AVAILABLE, null);
                return;
            }
        }

        player.SelectedCharacter = data.Character;
        await BroadcastLobbyStateAsync();
    }

    private async Task HandleReady(LobbyPlayer player, ReadyData data)
    {
        if (player.Client.Role == PlayerRole.SPECTATOR)
        {
            await player.Client.SendErrorAsync(
                ErrorCode.FORBIDDEN_PHASE_ACTION,
                "Spectators cannot be ready."
            );
            return;
        }

        if (data.Ready && player.SelectedCharacter == CharacterType.NONE)
        {
            await player.Client.SendErrorAsync(
                ErrorCode.FORBIDDEN_PHASE_ACTION,
                "You must select a character before you can be ready."
            );
            return;
        }

        player.IsReady = data.Ready;

        var allReady = _lobbyPlayers
            .Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI)
            .All(p => p.IsReady);

        if (allReady)
            await StartGameIfPossible();
        else
            await BroadcastLobbyStateAsync();
    }

    private async Task HandleLeaveSession(LobbyPlayer player, LeaveSessionData data)
    {
        await player.Client.DisconnectAsync("Player left the session");
        await _session.RemovePlayerAsync(player.Client.PlayerId);
    }
}
