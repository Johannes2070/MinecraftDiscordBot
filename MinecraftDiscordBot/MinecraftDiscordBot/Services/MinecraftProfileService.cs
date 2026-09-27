using System.Net;
using System.Net.Http.Json;

namespace MinecraftDiscordBot.Services
{
    public class MinecraftProfileService(HttpClient httpClient)
    {
        private readonly HttpClient _httpClient = httpClient;

        public async Task<MinecraftProfile?> GetProfileAsync(
            string playerName,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(playerName))
            {
                throw new ArgumentException(
                    "Minecraft player name cannot be empty.",
                    nameof(playerName));
            }

            var response = await _httpClient.GetAsync(
                $"users/profiles/minecraft/{Uri.EscapeDataString(playerName)}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var profile = await response.Content
                .ReadFromJsonAsync<MinecraftProfile>(
                    cancellationToken);

            return profile;
        }
    }

    public class MinecraftProfile
    {
        public required string Id { get; set; }

        public required string Name { get; set; }

        public Guid Uuid => Guid.ParseExact(Id, "N");
    }
}
