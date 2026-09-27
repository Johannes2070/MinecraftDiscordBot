using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Discord.Events
{
    public class MemberEvents
    {
        private readonly DiscordSocketClient _client;
        private readonly IDbContextFactory<BotDbContext> _dbContextFactory;
        private readonly IWhitelistService _whitelistService;

        public MemberEvents(
            DiscordSocketClient client,
            IDbContextFactory<BotDbContext> dbContextFactory,
            IWhitelistService whitelistService)
        {
            _client = client;
            _dbContextFactory = dbContextFactory;
            _whitelistService = whitelistService;

            _client.UserLeft += UserLeftAsync;
        }

        private async Task UserLeftAsync(SocketGuild guild, SocketUser user)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var discordAccount = await db.DiscordUsers
                .Include(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x => x.Id == user.Id);

            if (discordAccount == null)
            {
                return;
            }

            discordAccount.IsActive = Models.DiscordUserStatus.Inactive;
            discordAccount.LeftAt = DateTime.UtcNow;

            var activeAccounts = discordAccount.MinecraftAccounts
                .Where(x => x.RemovedAt == null)
                .ToList();

            foreach (var account in activeAccounts)
            {
                account.RemovedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();

            foreach (var account in activeAccounts)
            {
                await _whitelistService.RemoveAsync(account);
            }
        }
    }
}
