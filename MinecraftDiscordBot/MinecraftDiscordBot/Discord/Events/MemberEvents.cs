using Discord;
using Discord.WebSocket;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Discord.Events
{
    public class MemberEvents
    {
        private readonly DiscordSocketClient _client;
        private readonly MinecraftAccountService _minecraftAccountService;

        private bool _startupCheckCompleted;
        public MemberEvents(
            DiscordSocketClient client,
            MinecraftAccountService minecraftAccountService)
        {
            _client = client;
            _minecraftAccountService = minecraftAccountService;

            _client.UserLeft += UserLeftAsync;
            _client.Ready += ReadyAsync;
        }

        private async Task ReadyAsync()
        {
            if (_startupCheckCompleted)
                return;

            _startupCheckCompleted = true;

            // Startup-Abgleich

            var guild = _client.Guilds.FirstOrDefault();

            if (guild == null)
            {
                await Logger.LogAsync(
                    "[StartupCheck] Bot ist aktuell in keinem Server bzw. Server noch nicht im Cache..");
                return;
            }

            var minecraftAccounts = await _minecraftAccountService.ListMinecraftAccountsAsync();

            var activeDiscordUserIds = minecraftAccounts.Select(x => x.DiscordUser?.Id).OfType<ulong>().ToHashSet();

            var guildUsers = await guild.GetUsersAsync()
                .FlattenAsync();

            var guildUserIds = guildUsers
                .Select(x => x.Id)
                .ToHashSet();

            var missingUsers = activeDiscordUserIds
                .Except(guildUserIds)
                .ToList();

            foreach (var discordId in missingUsers)
            {
                try
                {
                    await _minecraftAccountService.DiscordUserLeaveAsync(discordId);
                }
                catch (Exception ex)
                {
                    await Logger.LogAsync(
                        $"[StartupCheck] Failed to process Discord user {discordId}:\n{ex}");
                }
            }

            await Logger.LogAsync(
                $"[StartupCheck] Completed. Checked={activeDiscordUserIds.Count}, Missing={missingUsers.Count}");
        }

        private Task UserLeftAsync(SocketGuild guild, SocketUser user)
        {
            return _minecraftAccountService.DiscordUserLeaveAsync(user.Id);
        }
    }
}
