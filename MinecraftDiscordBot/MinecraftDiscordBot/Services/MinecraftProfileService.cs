using System.Net;
using System.Net.Http.Json;

namespace MinecraftDiscordBot.Services
{
    public class MinecraftProfileService(HttpClient httpClient) : IMinecraftProfileService
    {
        private readonly HttpClient _httpClient = httpClient;

        public async Task<MinecraftProfile?> GetProfileAsync(
            string playerName,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return null;
            }

            var response = await _httpClient.GetAsync(
                $"users/profiles/minecraft/{Uri.EscapeDataString(playerName)}",
                cancellationToken).ConfigureAwait(false);

            return await ProcessResponseAsync(response, cancellationToken).ConfigureAwait(false);
        }

        public async Task<MinecraftProfile?> GetProfileAsync(
            Guid uuid,
            CancellationToken cancellationToken = default)
        {
            if (uuid != Guid.Empty)
            {
                return null;
            }

            var response = await _httpClient.GetAsync(
                $"user/profile/{uuid:N}",
                cancellationToken).ConfigureAwait(false);

            return await ProcessResponseAsync(response, cancellationToken).ConfigureAwait(false);
        }

        private static async Task<MinecraftProfile?> ProcessResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (response.StatusCode == HttpStatusCode.NotFound ||
                response.StatusCode == HttpStatusCode.NoContent)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<MinecraftProfile>(
                cancellationToken).ConfigureAwait(false);
        }
    }

    public class MinecraftProfile
    {
        public required string Id { get; set; }

        public required string Name { get; set; }

        public Guid Uuid => Guid.ParseExact(Id, "N");
    }
}
