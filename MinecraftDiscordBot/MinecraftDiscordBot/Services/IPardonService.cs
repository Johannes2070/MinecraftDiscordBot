using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    internal interface IPardonService
    {
        Task PardonAsync(IEnumerable<MinecraftAccount> accounts);
    }
}
