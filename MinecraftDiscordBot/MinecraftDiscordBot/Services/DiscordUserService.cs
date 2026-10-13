using Microsoft.EntityFrameworkCore;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    public class DiscordUserService
    {
        private readonly IDbContextFactory<BotDbContext> _dbFactory;
        public DiscordUserService(
            IDbContextFactory<BotDbContext> dbContextFactory)
        {
            _dbFactory = dbContextFactory;
        }

        public async Task<DiscordUser> GetUserAsync(ulong id, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            // Get or create Discord account in DB
            var discordAccount = await db.DiscordUsers
                .FirstOrDefaultAsync(x => x.Id == id, token).ConfigureAwait(false);

            if (discordAccount == null)
            {
                var newUser = new DiscordUser
                {
                    Id = id,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = DiscordUserStatus.Active,
                };

                var entry = db.DiscordUsers.Add(newUser);

                await db.SaveChangesAsync(token).ConfigureAwait(false);

                discordAccount = entry.Entity;
            }

            return discordAccount;
        }
    }
}
