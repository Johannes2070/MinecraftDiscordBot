using Discord;
using Discord.Interactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Models;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Discord.Commands
{
    [Group("ban", "Bannt Minecraft Accounts")]
    public class BanCommands : InteractionModuleBase<SocketInteractionContext>
    {
        private readonly BotConfiguration _configuration;
        private readonly IDbContextFactory<BotDbContext> _dbContextFactory;
        private readonly IBanService _banService;

        public BanCommands(
            IOptions<BotConfiguration> configuration,
            IDbContextFactory<BotDbContext> dbContextFactory,
            IBanService banService)
        {
            _configuration = configuration.Value;
            _dbContextFactory = dbContextFactory;
            _banService = banService;
        }

        [SlashCommand("discord", "Bans a Discord user.")]
        public async Task BanDiscord(
     [Summary("user", "The Discord user to ban.")]
    IUser user,

     [Summary("reason", "The reason for the ban.")]
    string reason)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var discordUser = await db.DiscordUsers
                .Include(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x => x.Id == user.Id);

            if (discordUser == null)
            {
                await FollowupAsync(
                    $"Discord user `{user.Username}` is not registered.",
                    ephemeral: true);
                return;
            }

            try
            {
                await BanDiscordUserAsync(db, discordUser, reason);
            }
            catch (InvalidOperationException ex)
            {
                await FollowupAsync(ex.Message, ephemeral: true);
                return;
            }

            await FollowupAsync(
                $"Discord user <@{user.Id}> has been banned.",
                ephemeral: true);
        }


        [SlashCommand("minecraft", "Bans a Minecraft account and its Discord owner.")]
        public async Task BanMinecraft(
            [Summary("name", "The Minecraft username.")]
            string name,

            [Summary("reason", "The reason for the ban.")]
            string reason)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var account = await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                    .ThenInclude(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x => x.Username == name);

            if (account == null)
            {
                await FollowupAsync(
                    $"No Minecraft account with the name `{name}` was found.",
                    ephemeral: true);
                return;
            }

            try
            {
                await BanDiscordUserAsync(db, account.DiscordUser, reason);
            }
            catch (InvalidOperationException ex)
            {
                await FollowupAsync(ex.Message, ephemeral: true);
                return;
            }

            await FollowupAsync(
                $"Minecraft account `{account.Username}` and its Discord owner have been banned.",
                ephemeral: true);
        }


        [SlashCommand("uuid", "Bans a Minecraft account by UUID.")]
        public async Task BanUuid(
    [Summary("uuid", "The Minecraft UUID.")]
    string uuid,

    [Summary("reason", "The reason for the ban.")]
    string reason)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            if (!Guid.TryParse(uuid, out var parsedUuid))
            {
                await FollowupAsync(
                    $"`{uuid}` is not a valid UUID.",
                    ephemeral: true);
                return;
            }

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var account = await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                    .ThenInclude(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x => x.Uuid == parsedUuid);

            if (account == null)
            {
                await FollowupAsync(
                    $"No Minecraft account with UUID `{parsedUuid}` was found.",
                    ephemeral: true);
                return;
            }

            try
            {
                await BanDiscordUserAsync(db, account.DiscordUser, reason);
            }
            catch (InvalidOperationException ex)
            {
                await FollowupAsync(ex.Message, ephemeral: true);
                return;
            }

            await FollowupAsync(
                $"Minecraft account `{account.Username}` and its Discord owner have been banned.");
        }

        private async Task BanDiscordUserAsync(
            BotDbContext db,
            DiscordUser discordUser,
            string reason)
        {
            // Check whether the Discord user is already banned
            var alreadyBanned = await db.Bans
                .AnyAsync(x =>
                    x.DiscordUserId == discordUser.Id &&
                    x.IsActive);

            if (alreadyBanned)
            {
                throw new InvalidOperationException(
                    $"Discord user <@{discordUser.Id}> is already banned.");
            }

            var activeAccounts = discordUser.MinecraftAccounts
                .Where(x => x.RemovedAt == null)
                .ToList();

            var ban = new Ban
            {
                DiscordUserId = discordUser.Id,
                Reason = reason,
                BannedByDiscordUserId = Context.User.Id,
                BannedAt = DateTime.UtcNow,
                IsActive = true
            };

            foreach (var account in activeAccounts)
            {
                account.RemovedAt = DateTime.UtcNow;

                ban.MinecraftAccounts.Add(account);
            }

            db.Bans.Add(ban);

            await db.SaveChangesAsync();

            if (activeAccounts.Count > 0)
            {
                await _banService.BanAsync(activeAccounts);
            }
        }

        private bool IsModerationChannel()
        {
            return Context.Channel.Id == _configuration.ModerationChannelId;
        }
    }
}
