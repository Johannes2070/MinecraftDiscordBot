namespace MinecraftDiscordBot.Services
{
    public interface IMinecraftProfileService
    {
        Task<MinecraftProfile?> GetProfileAsync(Guid uuid, CancellationToken cancellationToken = default);
        Task<MinecraftProfile?> GetProfileAsync(string playerName, CancellationToken cancellationToken = default);
    }
}