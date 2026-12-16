using Microsoft.EntityFrameworkCore;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Exceptions;
using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    public class MinecraftAccountService
    {
        private readonly IDbContextFactory<BotDbContext> _dbFactory;
        private readonly MinecraftProfileService _profileService;
        private readonly IWhitelistService _whitelistService;
        public MinecraftAccountService(
            IDbContextFactory<BotDbContext> dbContextFactory,
            MinecraftProfileService profileService,
            IWhitelistService whitelistService)
        {
            _whitelistService = whitelistService;
            _dbFactory = dbContextFactory;
            _profileService = profileService;
        }

        /// <summary>
        /// Marks a Discord user as inactive when they leave the Discord server
        /// and removes all active Minecraft accounts from the server whitelist.
        /// </summary>
        /// <param name="discordId">The Discord user ID.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task DiscordUserLeave(ulong discordId, CancellationToken token = default)
        {
            await Logger.LogAsync($"[DiscordLeave] Discord user left: DiscordId={discordId}").ConfigureAwait(false);
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var discordAccount = await db.DiscordUsers
                .Include(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x => x.Id == discordId, cancellationToken: token).ConfigureAwait(false);

            if (discordAccount == null)
            {
                await Logger.LogAsync($"[DiscordLeave] Discord user not found: DiscordId={discordId}").ConfigureAwait(false);
                return;
            }

            discordAccount.IsActive = DiscordUserStatus.Inactive;
            discordAccount.LeftAt = DateTime.UtcNow;

            var activeAccounts = discordAccount.MinecraftAccounts
                .Where(x => x.RemovedAt == null)
                .ToList();

            foreach (var account in activeAccounts)
            {
                account.RemovedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(token).ConfigureAwait(false);

            await Logger.LogAsync($"[DiscordLeave] Discord user deactivated: DiscordId={discordId}, MinecraftAccounts={activeAccounts.Count}").ConfigureAwait(false);

            foreach (var account in activeAccounts)
            {
                try
                {
                    await _whitelistService.RemoveAsync(account);

                    await Logger.LogAsync($"[DiscordLeave] Minecraft account removed from whitelist: UUID={account.Uuid}");
                }
                catch (Exception ex)
                {
                    await Logger.LogAsync($"[DiscordLeave] Failed to remove Minecraft account from whitelist: DiscordId={discordId}, MinecraftUuid={account.Uuid}\n{ex}");
                }
            }

            await Logger.LogAsync($"[DiscordLeave] Processing completed: DiscordId={discordId}, RemovedAccounts={activeAccounts.Count}").ConfigureAwait(false);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="name"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        public async Task<MinecraftAccount?> GetMinecraftAccountAsync(string name, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token);

            return await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                .Include(x => x.Bans)
                .FirstOrDefaultAsync(x => x.Username == name, cancellationToken: token);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="token"></param>
        /// <returns></returns>
        public async Task<List<MinecraftAccount>> ListMinecraftAccountsAsync(CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            return await db.MinecraftAccounts
                .Include(x => x.DiscordUser)
                .Where(x => x.RemovedAt == null)
                .OrderBy(x => x.Username)
                .ToListAsync(cancellationToken: token).ConfigureAwait(false);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="discordId"></param>
        /// <param name="minecraftUsername"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        public async Task<RegistrationResult> AddAsync(ulong discordId, string minecraftUsername, CancellationToken token = default)
        {
            await Logger.LogAsync($"[Registration] Registration attempt: DiscordId={discordId}, MinecraftName={minecraftUsername}").ConfigureAwait(false);

            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var user = await GetUserAsync(db, discordId, token).ConfigureAwait(false);
            MinecraftAccount account;
            try
            {
                account = await GetAccountOrCreateAsync(db, minecraftUsername, token).ConfigureAwait(false);
            }
            catch (MinecraftPlayerNotFoundException)
            {
                await db.SaveChangesAsync(token).ConfigureAwait(false);
                await Logger.LogAsync($"[Registration] Account not found: DiscordId={discordId}, MinecraftName={minecraftUsername}").ConfigureAwait(false);
                return RegistrationResult.AccountNotFound;
            }


            if (account.DiscordUserId != null)
            {
                if (account.DiscordUserId.Value != user.Id)
                {
                    await db.SaveChangesAsync(token).ConfigureAwait(false);
                    await Logger.LogAsync($"[Registration] Registration rejected: Minecraft account {account.Uuid} belongs to another Discord user {account.DiscordUserId.Value}.").ConfigureAwait(false);
                    return RegistrationResult.RegisteredToOtherDiscordUser;
                }

                if (account.RemovedAt == null)
                {
                    await Logger.LogAsync($"[Registration] Account already registered: DiscordId={discordId}, MinecraftName={account.Username}").ConfigureAwait(false);
                    await db.SaveChangesAsync(token).ConfigureAwait(false);
                    return RegistrationResult.AlreadyRegistered;
                }
            }
            else
            {
                account.SetDiscordUser(user);
            }

            var MinecraftAccountIsBanned = await db.Bans.Where(x => x.IsActive && x.MinecraftAccounts.Any(x => x.Uuid == account.Uuid)).AnyAsync(cancellationToken: token).ConfigureAwait(false);

            if (MinecraftAccountIsBanned)
            {
                await Logger.LogAsync($"[Registration] Registration rejected: Minecraft account is banned. MinecraftName={account.Username}").ConfigureAwait(false);
                await db.SaveChangesAsync(token).ConfigureAwait(false);
                return RegistrationResult.MinecraftAccountBanned;
            }

            // Check whether the Discord user is currently banned
            var DiscordAccountIsBanned = await db.Bans
                .Include(x => x.MinecraftAccounts)
                .FirstOrDefaultAsync(x =>
                    x.DiscordUserId == user.Id &&
                    x.IsActive, cancellationToken: token).ConfigureAwait(false);

            if (DiscordAccountIsBanned != null)
            {
                // Account is registered, but not active because the owner is banned
                account.RemovedAt = DateTime.UtcNow;

                // Add the new Minecraft account to the existing ban
                DiscordAccountIsBanned.MinecraftAccounts.Add(account);

                db.MinecraftAccounts.Add(account);

                await db.SaveChangesAsync(token).ConfigureAwait(false);
                await Logger.LogAsync($"[Registration] Account registered but inactive: DiscordId={discordId}, MinecraftName={account.Username}. Discord user is banned.");
                return RegistrationResult.RegisteredButBanned;
            }

            account.RemovedAt = null;

            await db.SaveChangesAsync(token);

            await _whitelistService.AddAsync(account);

            await Logger.LogAsync($"[Registration] Registration successful: DiscordId={discordId}, MinecraftName={account.Username}");
            return RegistrationResult.Success;
        }


        /// <summary>
        /// Releases a Minecraft account from its current Discord user,
        /// allowing it to be claimed by another Discord user.
        /// </summary>
        /// <param name="minecraftUsername">The Minecraft username.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the account was found and processed; otherwise false.</returns>
        public async Task<bool> RemoveAsync(string minecraftUsername, CancellationToken token = default)
        {
            await Logger.LogAsync($"[AccountRemoval] Removal requested: MinecraftName={minecraftUsername}").ConfigureAwait(false);

            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            MinecraftAccount? minecraftAccount;
            try
            {
                var accountResult = await GetAccountAsync(db, minecraftUsername, token: token).ConfigureAwait(false);

                minecraftAccount = accountResult switch
                {
                    AccountAndProfile(var account, _) => account,
                    AccountOnly(var account) => account,
                    _ => null
                };
            }
            catch (MinecraftPlayerNotFoundException)
            {
                minecraftAccount = null;
            }

            if (minecraftAccount == null)
            {
                await Logger.LogAsync($"[AccountRemoval] Account not found: MinecraftName={minecraftUsername}").ConfigureAwait(false);
                return false;
            }

            var bans = await db.Bans.Include(x => x.MinecraftAccounts).Where(x => x.IsActive && x.DiscordUserId != null && x.MinecraftAccounts.Any(x => x.Uuid == minecraftAccount.Uuid)).ToListAsync(cancellationToken: token).ConfigureAwait(false);

            foreach (var ban in bans)
            {
                ban.MinecraftAccounts.Remove(minecraftAccount);
                await Logger.LogAsync($"[AccountRemoval] Removed Minecraft account {minecraftAccount.Uuid} from Discord ban {ban.Id}.");
            }

            var previousDiscordId = minecraftAccount.DiscordUserId;

            minecraftAccount.SetDiscordUser(null);
            minecraftAccount.RemovedAt = DateTime.UtcNow;

            bool wasActive = minecraftAccount.RemovedAt == null;

            await db.SaveChangesAsync(token).ConfigureAwait(false);

            await Logger.LogAsync($"[AccountRemoval] Account released: MinecraftUuid={minecraftAccount.Uuid}, PreviousDiscordId={previousDiscordId?.ToString() ?? "None"}, WasActive={wasActive}, RemovedBanReferences={bans.Count}").ConfigureAwait(false);

            if (wasActive)
            {
                await _whitelistService.RemoveAsync(minecraftAccount);
                await Logger.LogAsync($"[AccountRemoval] Account removed from whitelist: MinecraftUuid={minecraftAccount.Uuid}").ConfigureAwait(false);
            }

            await Logger.LogAsync($"[AccountRemoval] Removal completed: MinecraftName={minecraftUsername}, MinecraftUuid={minecraftAccount.Uuid}").ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="minecraftUsername"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        private async Task<MinecraftAccount> GetAccountOrCreateAsync(BotDbContext db, string minecraftUsername, CancellationToken token = default)
        {
            var result = await GetAccountAsync(db, minecraftUsername, true, token).ConfigureAwait(false);

            return result switch
            {
                AccountAndProfile(var account, _) => account,
                AccountOnly(var account) => account,
                ProfileOnly(var profile) => await CreateAccountAsync(db, profile, token).ConfigureAwait(false),
                null => throw new NullReferenceException(nameof(result)),
                _ => throw new InvalidOperationException("Unknown result type.")
            };
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="db"></param>
        /// <param name="minecraftUsername"></param>
        /// <param name="update"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        private async Task<MinecraftAccountResult> GetAccountAsync(BotDbContext db, string minecraftUsername, bool update = false, CancellationToken token = default)
        {
            var account = await GetAccountDBAsync(db, minecraftUsername, token).ConfigureAwait(false);

            if (account != null)
            {
                return new AccountOnly(account);
            }

            // Get Profile from Mojang
            var profile = (await _profileService.GetProfileAsync(minecraftUsername, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(minecraftUsername);

            account = await GetAccountDBAsync(db, profile.Uuid, token).ConfigureAwait(false);

            if (account != null && update)
            {
                if (account.RemovedAt != null)
                {
                    UpdateAccount(account, profile);
                }

                return new AccountAndProfile(account, profile);
            }

            return new ProfileOnly(profile);
        }

        public abstract record MinecraftAccountResult;

        public sealed record AccountOnly(MinecraftAccount Account)
            : MinecraftAccountResult;

        public sealed record ProfileOnly(MinecraftProfile Profile)
            : MinecraftAccountResult;

        public sealed record AccountAndProfile(
            MinecraftAccount Account,
            MinecraftProfile Profile)
            : MinecraftAccountResult;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="uuid"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        public async Task<MinecraftAccount> GetAccountAsync(Guid uuid, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var account = await GetAccountDBAsync(db, uuid, token).ConfigureAwait(false);
            if (account != null)
            {
                return account;
            }

            // Get Profile from Mojang
            var profile = (await _profileService.GetProfileAsync(uuid, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(uuid);

            return await CreateAccountAsync(db, profile, token).ConfigureAwait(false);
        }

        private static void UpdateAccount(MinecraftAccount account, MinecraftProfile profile)
        {
            account.Username = profile.Name;
        }

        private static async Task<MinecraftAccount> CreateAccountAsync(BotDbContext db, MinecraftProfile minecraftProfile, CancellationToken token = default)
        {
            MinecraftAccount account = new()
            {
                Username = minecraftProfile.Name,
                Uuid = minecraftProfile.Uuid,
                RegisteredAt = DateTime.UtcNow,
            };

            var entity = db.MinecraftAccounts.Add(account);
            return entity.Entity;
        }

        private static async Task<MinecraftAccount?> GetAccountDBAsync(BotDbContext db, Guid uuid, CancellationToken token = default)
        {
            var existingAccount = await db.MinecraftAccounts
                .FirstOrDefaultAsync(x => x.Uuid == uuid, cancellationToken: token).ConfigureAwait(false);

            return existingAccount;
        }

        private static async Task<MinecraftAccount?> GetAccountDBAsync(BotDbContext db, string name, CancellationToken token = default)
        {
            var existingAccount = await db.MinecraftAccounts
                .FirstOrDefaultAsync(x => x.Username == name, cancellationToken: token).ConfigureAwait(false);

            return existingAccount;
        }


        private static async Task<DiscordUser> GetUserAsync(BotDbContext db, ulong id, CancellationToken token = default)
        {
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
                return entry.Entity;
            }

            return discordAccount;
        }
    }

    public enum RegistrationResult
    {
        Success,
        AccountNotFound,
        AlreadyRegistered,
        RegisteredToOtherDiscordUser,
        MinecraftAccountBanned,
        RegisteredButBanned
    }
}
