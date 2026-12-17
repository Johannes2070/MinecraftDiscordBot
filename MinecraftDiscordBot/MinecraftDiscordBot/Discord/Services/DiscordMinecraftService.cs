using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Models;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Discord.Services
{
    internal class DiscordMinecraftService(
   DiscordSocketClient client,
   IOptions<BotConfiguration> configuration) :
    IWhitelistService,
    IBanService,
    IPardonService
    {
        private readonly DiscordSocketClient _client = client;
        private readonly BotConfiguration _configuration = configuration.Value;

        public async Task AddAsync(MinecraftAccount account)
        {
            await SendActionAsync(
                $"[WHITELIST ADD] `{account.Username}` ({account.Uuid})");
        }

        public async Task RemoveAsync(MinecraftAccount account)
        {
            await SendActionAsync(
                $"[WHITELIST REMOVE] `{account.Username}` ({account.Uuid})");
        }

        public async Task BanAsync(IEnumerable<MinecraftAccount> accounts, string reason)
        {
            foreach (var account in accounts)
            {
                await SendActionAsync(
                    $"[BAN] `{account.Username}` ({account.Uuid}) for \"{reason}\"");
            }
        }

        public async Task PardonAsync(IEnumerable<MinecraftAccount> accounts)
        {
            foreach (var account in accounts)
            {
                await SendActionAsync(
                    $"[PARDON] `{account.Username}` ({account.Uuid})");
            }
        }

        private async Task SendActionAsync(string message)
        {
            if (_configuration.ActionChannelId == null)
            {
                throw new InvalidOperationException(
                    $"Discord action channel with ID is null.");
            }
            var channel = _client.GetChannel(_configuration.ActionChannelId.Value);

            if (channel is not IMessageChannel messageChannel)
            {
                throw new InvalidOperationException(
                    $"Discord action channel with ID " +
                    $"{_configuration.ActionChannelId} was not found.");
            }

            await messageChannel.SendMessageAsync(message);
        }
    }
}
