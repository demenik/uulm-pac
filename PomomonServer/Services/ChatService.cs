using PomomonServer.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Service for interacting with the external Chat API to manage game session chatrooms.
    /// </summary>
    public class ChatService
    {
        private readonly HttpClient _httpClient;
        private readonly string? _botToken;
        private readonly string? _chatUrl;
        private readonly ILogger<ChatService> _logger;

        /// <summary> Wether the chat feature is correctly configured and available to use. </summary>
        public bool IsAvailable =>
            !string.IsNullOrEmpty(_chatUrl) && !string.IsNullOrEmpty(_botToken);

        /// <summary>
        /// Gets the full chat URL including the API path.
        /// </summary>
        public string? ChatUrl => _chatUrl;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChatService"/> class.
        /// </summary>
        /// <param name="httpClient">The HTTP client used for API requests.</param>
        /// <param name="configuration">The application configuration for environment variables.</param>
        /// <param name="logger">The logger for diagnostic messages.</param>
        public ChatService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ChatService> logger
        )
        {
            _httpClient = httpClient;
            _logger = logger;
            _chatUrl = configuration.GetValue<string>("CHAT_URL");
            _botToken = configuration.GetValue<string>("BOT_TOKEN");

            if (string.IsNullOrEmpty(_chatUrl))
                _logger.LogWarning(
                    "CHAT_URL is not configured. Chat integration will be disabled."
                );

            if (string.IsNullOrEmpty(_botToken))
                _logger.LogWarning(
                    "BOT_TOKEN is not configured. Chat integration will be disabled."
                );

            if (!string.IsNullOrEmpty(_chatUrl))
                _httpClient.BaseAddress = new Uri(_chatUrl.TrimEnd('/') + "/");

            if (!string.IsNullOrEmpty(_botToken))
                _httpClient.DefaultRequestHeaders.Add("X-Bot-Token", _botToken);
        }

        /// <summary>
        /// Creates a new chatroom for a game session.
        /// </summary>
        /// <param name="sessionName">The name of the session, used for the chatroom name.</param>
        /// <returns>The created chatroom response, or null if creation failed or is disabled.</returns>
        public async Task<CreateChatroomResponse?> CreateChatroomAsync(string sessionName)
        {
            if (!IsAvailable)
                return null;

            try
            {
                var request = new CreateChatroomRequest
                {
                    Name = $"Lobby: {sessionName}",
                    Description = $"Chat for game session {sessionName}",
                    IsPublic = true,
                    BotsAllowed = false,
                    IsUnlisted = true,
                };

                var response = await _httpClient.PostAsJsonAsync("chatrooms", request);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<CreateChatroomResponse>();
                }

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError(
                    "Failed to create chatroom. Status: {Status}, Error: {Error}",
                    response.StatusCode,
                    error
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while creating chatroom.");
            }

            return null;
        }

        /// <summary>
        /// Deletes an existing chatroom.
        /// </summary>
        /// <param name="chatroomId">The unique identifier of the chatroom to delete.</param>
        /// <returns>True if deletion was successful.</returns>
        public async Task<bool> DeleteChatroomAsync(Guid chatroomId)
        {
            if (!IsAvailable)
                return false;

            try
            {
                var response = await _httpClient.DeleteAsync($"chatrooms/{chatroomId}");
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError(
                    "Failed to delete chatroom {Id}. Status: {Status}, Error: {Error}",
                    chatroomId,
                    response.StatusCode,
                    error
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while deleting chatroom {Id}.", chatroomId);
            }

            return false;
        }

        /// <summary>
        /// Removes a member (player or bot) from a chatroom.
        /// </summary>
        /// <param name="chatroomId">The ID of the chatroom.</param>
        /// <param name="userId">The ID of the user to remove.</param>
        /// <returns>True if removal was successful.</returns>
        public async Task<bool> RemoveMemberAsync(Guid chatroomId, Guid userId)
        {
            if (!IsAvailable)
                return false;

            try
            {
                var response = await _httpClient.DeleteAsync(
                    $"chatrooms/{chatroomId}/members/{userId}"
                );
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError(
                    "Failed to remove member {UserId} from chatroom {RoomId}. Status: {Status}, Error: {Error}",
                    userId,
                    chatroomId,
                    response.StatusCode,
                    error
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Exception while removing member {UserId} from chatroom {RoomId}.",
                    userId,
                    chatroomId
                );
            }

            return false;
        }
    }
}
