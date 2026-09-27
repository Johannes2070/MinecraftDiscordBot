using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    public interface IWhitelistService
    {
        Task AddAsync(MinecraftAccount account);

        Task RemoveAsync(MinecraftAccount account);
    }
}
