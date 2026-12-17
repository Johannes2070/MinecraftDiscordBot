using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    public interface IPardonService
    {
        Task PardonAsync(IEnumerable<MinecraftAccount> accounts);
    }
}
