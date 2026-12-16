using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    public interface IBanService
    {
        Task BanAsync(IEnumerable<MinecraftAccount> accounts, string reason);
    }
}
