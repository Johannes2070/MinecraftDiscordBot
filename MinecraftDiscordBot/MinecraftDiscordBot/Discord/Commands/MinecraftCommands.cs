using Discord.Interactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Models;
using MinecraftDiscordBot.Services;
using System.Text;

namespace MinecraftDiscordBot.Discord.Commands
{
    [Group("minecraft", "Minecraft account management")]
    public class MinecraftCommands : InteractionModuleBase<SocketInteractionContext>
    {
        private readonly BotConfiguration _configuration;
        private readonly IDbContextFactory<BotDbContext> _dbFactory;
        private readonly MinecraftProfileService _profileService;
        private readonly IWhitelistService _whitelistService;

        public MinecraftCommands(
            IOptions<BotConfiguration> configuration,
            IDbContextFactory<BotDbContext> dbFactory,
            MinecraftProfileService profileService,
            IWhitelistService whitelistService)
        {
            _configuration = configuration.Value;
            _dbFactory = dbFactory;
            _profileService = profileService;
            _whitelistService = whitelistService;
        }

        [SlashCommand("add", "Register a Minecraft account.")]
        public async Task Add(string name)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();

            // Get or create Discord account in DB
            var discordAccount = await db.DiscordUsers
                .FirstOrDefaultAsync(x => x.Id == Context.User.Id);

            if (discordAccount == null)
            {
                discordAccount = new DiscordUser
                {
                    Id = Context.User.Id,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = DiscordUserStatus.Active,
                };

                db.DiscordUsers.Add(discordAccount);
            }

            if (!IsUserChannel())
            {
                await RespondAsync(
                    "This command can only be used in the Minecraft user channel.",
                    ephemeral: true);

                return;
            }

            // Check if this Minecraft account is already registered
            var existingAccount = await db.MinecraftAccounts
                .FirstOrDefaultAsync(x => x.Username == name);

            if (existingAccount != null)
            {
                var hasAktiveBans = await db.Bans.Where(x => x.IsActive && x.MinecraftAccounts.Contains(existingAccount)).AnyAsync();

                if (!hasAktiveBans)
                {
                    await RespondAsync(
                        $"Minecraft account `{existingAccount.Username}` was readded.",
                        ephemeral: true);
                    return;
                }

                await RespondAsync(
                    $"This Minecraft account is already registered.",
                    ephemeral: true);

                return;
            }

            // Get UUID from Mojang
            var profile = await _profileService.GetProfileAsync(name);

            if (profile == null)
            {
                await RespondAsync(
                    $"Minecraft player `{name}` was not found.",
                    ephemeral: true);

                return;
            }

            // Check if this Minecraft account is already registered
            existingAccount = await db.MinecraftAccounts
                .FirstOrDefaultAsync(x => x.Uuid == profile.Uuid);

            if (existingAccount != null)
            {
                await RespondAsync(
                    $"This Minecraft account is already registered.",
                    ephemeral: true);

                return;
            }

            var account = new MinecraftAccount
            {
                Uuid = profile.Uuid,
                Username = profile.Name,
                DiscordUserId = Context.User.Id,
                RegisteredAt = DateTime.UtcNow,
                DiscordUser = discordAccount
            };

            // Check whether the Discord user is currently banned
            var activeBan = await db.Bans
                .Include(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x =>
                    x.DiscordUserId == Context.User.Id &&
                    x.IsActive);

            if (activeBan != null)
            {
                // Account is registered, but not active because the owner is banned
                account.RemovedAt = DateTime.UtcNow;

                // Add the new Minecraft account to the existing ban
                activeBan.MinecraftAccounts.Add(account);

                db.MinecraftAccounts.Add(account);

                await db.SaveChangesAsync();

                await RespondAsync(
                    $"Minecraft account `{account.Username}` was registered, but it is currently banned.",
                    ephemeral: true);

                return;
            }

            // Normal registration
            db.MinecraftAccounts.Add(account);

            await db.SaveChangesAsync();

            await _whitelistService.AddAsync(account);

            await RespondAsync(
                $"Minecraft account `{account.Username}` was registered.",
                ephemeral: true);
        }

        [SlashCommand("remove", "Remove a Minecraft account.")]
        public async Task Remove(string name)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            await using var db = await _dbFactory.CreateDbContextAsync();

            var account = await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                .FirstOrDefaultAsync(x =>
                    x.Username == name &&
                    x.RemovedAt == null);

            if (account == null)
            {
                await FollowupAsync(
                    $"No active Minecraft account with the name `{name}` was found.",
                    ephemeral: true);

                return;
            }

            account.RemovedAt = DateTime.UtcNow;

            await db.SaveChangesAsync();

            await _whitelistService.RemoveAsync(account);

            await FollowupAsync($"Minecraft account `{account.Username}` was removed from the whitelist.");
        }

        [SlashCommand("list", "List registered Minecraft accounts.")]
        public async Task List()
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            await using var db = await _dbFactory.CreateDbContextAsync();

            var accounts = await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                .Where(x => x.RemovedAt == null)
                .OrderBy(x => x.Username)
                .ToListAsync();

            if (accounts.Count == 0)
            {
                await FollowupAsync(
                    "There are currently no registered Minecraft accounts.");

                return;
            }

            var message = new StringBuilder();

            message.AppendLine("**Registered Minecraft accounts:**");
            message.AppendLine();

            foreach (var account in accounts)
            {
                message.AppendLine(
                    $"• `{account.Username}` — <@{account.DiscordUserId}>");
            }

            await FollowupAsync(message.ToString());
        }

        [SlashCommand("info", "Show information about a Minecraft account.")]
        public async Task Info(string name)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            await using var db = await _dbFactory.CreateDbContextAsync();

            var account = await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                .Include(x => x.Bans)
                .FirstOrDefaultAsync(x => x.Username == name);

            if (account == null)
            {
                await FollowupAsync(
                    $"No Minecraft account with the name `{name}` was found.",
                    ephemeral: true);

                return;
            }

            var status = account.RemovedAt == null ? "Active" : "Removed";

            var message = new StringBuilder();

            message.AppendLine($"**Minecraft Account: {account.Username}**");
            message.AppendLine($"UUID: `{account.Uuid}`");
            message.AppendLine($"Owner: <@{account.DiscordUserId}>");
            message.AppendLine($"Status: **{status}**");
            message.AppendLine(
                $"Registered: <t:{new DateTimeOffset(account.RegisteredAt).ToUnixTimeSeconds()}:F>");

            if (account.RemovedAt.HasValue)
            {
                message.AppendLine(
                    $"Removed: <t:{new DateTimeOffset(account.RemovedAt.Value).ToUnixTimeSeconds()}:F>");
            }

            var activeBan = account.Bans
                .FirstOrDefault(x => x.IsActive);

            if (activeBan != null)
            {
                message.AppendLine();
                message.AppendLine("**Active Ban**");
                message.AppendLine($"Reason: {activeBan.Reason}");
                message.AppendLine(
                    $"Banned: <t:{new DateTimeOffset(activeBan.BannedAt).ToUnixTimeSeconds()}:F>");
                message.AppendLine($"Banned by: <@{activeBan.BannedByDiscordUserId}>");
            }

            await FollowupAsync(message.ToString());
        }

        private bool IsUserChannel()
        {
            return Context.Channel.Id == _configuration.UserChannelId;
        }

        private bool IsModerationChannel()
        {
            return Context.Channel.Id == _configuration.ModerationChannelId;
        }
    }
}
