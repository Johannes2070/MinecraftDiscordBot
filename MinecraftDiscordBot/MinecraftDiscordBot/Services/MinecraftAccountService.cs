using Microsoft.EntityFrameworkCore;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Exceptions;
using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Services
{
    public class MinecraftAccountService
    {
        private readonly IDbContextFactory<BotDbContext> _dbFactory;
        private readonly IMinecraftProfileService _profileService;
        private readonly IWhitelistService _whitelistService;
        private readonly IBanService _banService;
        public MinecraftAccountService(
            IDbContextFactory<BotDbContext> dbContextFactory,
            IMinecraftProfileService profileService,
            IWhitelistService whitelistService,
            IBanService banService)
        {
            _whitelistService = whitelistService;
            _dbFactory = dbContextFactory;
            _profileService = profileService;
            _banService = banService;
        }

        /// <summary>
        /// Bans a Discord user and automatically includes all Minecraft accounts
        /// associated with that user in the ban.
        /// </summary>
        /// <param name="discordId">The Discord user ID of the user to ban.</param>
        /// <param name="reason">The reason for the ban.</param>
        /// <param name="bannedByDiscordUserId">The Discord user ID of the user issuing the ban.</param>
        /// <param name="token">A cancellation token to cancel the operation.</param>
        /// <returns>
        /// <see cref="BanResult.Success"/> if the Discord user was successfully banned;
        /// <see cref="BanResult.AlreadyBanned"/> if the Discord user is already banned.
        /// </returns>
        public async Task<BanResult> BanDiscordAsync(ulong discordId, string reason, ulong bannedByDiscordUserId, CancellationToken token = default)
        {
            await Logger.LogAsync($"[Ban] Starting Discord ban for user {discordId}.").ConfigureAwait(false);

            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var discordUser = await GetDiscordUserOrCreateAsync(db, discordId, x => x.Include(x => x.MinecraftAccounts), token).ConfigureAwait(false);

            BanResult banResult = await BanDiscordUserAsync(db, discordUser, reason, bannedByDiscordUserId, token).ConfigureAwait(false);

            await Logger.LogAsync(banResult switch
            {
                BanResult.Success =>
                    $"[Ban] Discord user {discordId} was successfully banned by {bannedByDiscordUserId}.",

                BanResult.AlreadyBanned =>
                    $"[Ban] Discord user {discordId} is already banned.",

                _ =>
                    $"[Ban] Discord ban for user {discordId} returned unexpected result: {banResult}."
            }).ConfigureAwait(false);

            return banResult;
        }

        /// <summary>
        /// Bans a Minecraft account identified by its username.
        /// If the Minecraft account is associated with a Discord user,
        /// the Discord user and all their associated Minecraft accounts are banned.
        /// Otherwise, only the specified Minecraft account is banned.
        /// </summary>
        /// <param name="minecraftUsername">The Minecraft username of the account to ban.</param>
        /// <param name="reason">The reason for the ban.</param>
        /// <param name="bannedByDiscordUserId">The Discord user ID of the user issuing the ban.</param>
        /// <param name="token">A cancellation token to cancel the operation.</param>
        /// <returns>
        /// <see cref="BanResult.Success"/> if the Minecraft account was successfully banned;
        /// <see cref="BanResult.AlreadyBanned"/> if the account or its associated Discord user is already banned;
        /// <see cref="BanResult.MinecraftAccountNotFound"/> if the Minecraft account could not be found.
        /// </returns>
        public async Task<BanResult> BanMinecraftAsync(string minecraftUsername, string reason, ulong bannedByDiscordUserId, CancellationToken token = default)
        {
            await Logger.LogAsync($"[Ban] Starting Minecraft ban for username '{minecraftUsername}'.").ConfigureAwait(false);

            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            try
            {
                var account = await GetAccountOrCreateAsync(
                    db,
                    minecraftUsername,
                    x => x.Include(x => x.DiscordUser).
                        ThenInclude(x => x!.MinecraftAccounts),
                    token).ConfigureAwait(false);

                BanResult banResult = await BanMinecraftAccountAsync(db, account, reason, bannedByDiscordUserId, token).ConfigureAwait(false);

                await Logger.LogAsync($"[Ban] Minecraft account '{account.Account.Username}' ({account.Account.Uuid}) ban result: {banResult}.").ConfigureAwait(false);

                return banResult;
            }
            catch (MinecraftPlayerNotFoundException)
            {
                await Logger.LogAsync($"[Ban] Minecraft account '{minecraftUsername}' was not found.").ConfigureAwait(false);

                return BanResult.MinecraftAccountNotFound;
            }

        }

        /// <summary>
        /// Bans a Minecraft account identified by its UUID.
        /// If the Minecraft account is associated with a Discord user,
        /// the Discord user and all their associated Minecraft accounts are banned.
        /// Otherwise, only the specified Minecraft account is banned.
        /// </summary>
        /// <param name="minecraftUuid">The UUID of the Minecraft account to ban.</param>
        /// <param name="reason">The reason for the ban.</param>
        /// <param name="bannedByDiscordUserId">The Discord user ID of the user issuing the ban.</param>
        /// <param name="token">A cancellation token to cancel the operation.</param>
        /// <returns>
        /// <see cref="BanResult.Success"/> if the Minecraft account was successfully banned;
        /// <see cref="BanResult.AlreadyBanned"/> if the account or its associated Discord user is already banned;
        /// <see cref="BanResult.MinecraftAccountNotFound"/> if the Minecraft account could not be found.
        /// </returns>
        public async Task<BanResult> BanUuidAsync(Guid minecraftUuid, string reason, ulong bannedByDiscordUserId, CancellationToken token = default)
        {
            await Logger.LogAsync($"[Ban] Starting Minecraft ban for UUID {minecraftUuid}.").ConfigureAwait(false);

            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            try
            {
                var account = await GetAccountOrCreateAsync(
                    db,
                    minecraftUuid,
                    x => x.Include(x => x.DiscordUser).
                        ThenInclude(x => x!.MinecraftAccounts),
                    token).ConfigureAwait(false);

                BanResult banResult = await BanMinecraftAccountAsync(db, account, reason, bannedByDiscordUserId, token).ConfigureAwait(false);

                await Logger.LogAsync($"[Ban] Minecraft account '{account.Account.Username}' ({account.Account.Uuid}) ban result: {banResult}.").ConfigureAwait(false);

                return banResult;
            }
            catch (MinecraftPlayerNotFoundException)
            {
                await Logger.LogAsync($"[Ban] Minecraft account with UUID {minecraftUuid} was not found.").ConfigureAwait(false);

                return BanResult.MinecraftAccountNotFound;
            }
        }

        /// <summary>
        /// Bans a Minecraft account or, if it is associated with a Discord user,
        /// delegates the operation to <see cref="BanDiscordUserAsync"/>.
        /// </summary>
        /// <param name="db">The database context used for the operation.</param>
        /// <param name="accountResult">The Minecraft account to ban.</param>
        /// <param name="reason">The reason for the ban.</param>
        /// <param name="bannedByDiscordUserId">The Discord user ID of the user issuing the ban.</param>
        /// <param name="token">A cancellation token to cancel the operation.</param>
        /// <returns>
        /// <see cref="BanResult.Success"/> if the Minecraft account was successfully banned;
        /// <see cref="BanResult.AlreadyBanned"/> if the account or its associated Discord user is already banned.
        /// </returns>
        private async Task<BanResult> BanMinecraftAccountAsync(BotDbContext db, GetAccountOrCreateResult accountResult, string reason, ulong bannedByDiscordUserId, CancellationToken token = default)
        {
            var account = accountResult.Account;

            if (account.DiscordUser != null)
            {
                await Logger.LogAsync($"[Ban] Minecraft account '{account.Username}' ({account.Uuid}) belongs to Discord user {account.DiscordUser.Id}. Applying Discord ban.").ConfigureAwait(false);

                return await BanDiscordUserAsync(db, account.DiscordUser, reason, bannedByDiscordUserId, token).ConfigureAwait(false);
            }

            // Check whether the MinecraftAccount user is already banned
            var alreadyBanned = await db.Bans
                .AnyAsync(x =>
                        x.MinecraftAccounts.Any(x => x.Uuid == account.Uuid) &&
                        x.IsActive,
                    cancellationToken: token).ConfigureAwait(false);

            if (alreadyBanned)
            {
                await Logger.LogAsync($"[Ban] Minecraft account '{account.Username}' ({account.Uuid}) is already banned.").ConfigureAwait(false);

                return BanResult.AlreadyBanned;
            }

            var bannedByDiscordUser = await GetDiscordUserOrCreateAsync(db, bannedByDiscordUserId, token: token).ConfigureAwait(false);

            var bannedAt = DateTime.UtcNow;

            var ban = new Ban
            {
                Reason = reason,
                BannedByDiscordUserId = bannedByDiscordUser.Id,
                BannedAt = bannedAt,
                IsActive = true
            };

            if (accountResult.Status == AccountStatus.Created)
            {
                account.RemovedAt = bannedAt;
            }

            await UpdateAccountAsync(account, token).ConfigureAwait(false);
            ban.MinecraftAccounts.Add(account);

            db.Bans.Add(ban);

            await db.SaveChangesAsync(token);

            await _banService.BanAsync([account], reason).ConfigureAwait(false);

            await Logger.LogAsync($"[Ban] Minecraft account '{account.Username}' ({account.Uuid}) was banned by Discord user {bannedByDiscordUserId}.").ConfigureAwait(false);

            return BanResult.Success;
        }

        /// <summary>
        /// Bans a Discord user and all Minecraft accounts associated with that user.
        /// </summary>
        /// <param name="db">The database context used for the operation.</param>
        /// <param name="discordUser">The Discord user to ban.</param>
        /// <param name="reason">The reason for the ban.</param>
        /// <param name="bannedByDiscordUserId">The Discord user ID of the user issuing the ban.</param>
        /// <param name="token">A cancellation token to cancel the operation.</param>
        /// <returns>
        /// <see cref="BanResult.Success"/> if the Discord user and all associated Minecraft accounts were successfully banned;
        /// <see cref="BanResult.AlreadyBanned"/> if the Discord user is already banned.
        /// </returns>
        private async Task<BanResult> BanDiscordUserAsync(BotDbContext db, DiscordUser discordUser, string reason, ulong bannedByDiscordUserId, CancellationToken token = default)
        {
            // Check whether the Discord user is already banned
            var alreadyBanned = await db.Bans
                .AnyAsync(x =>
                        x.DiscordUserId == discordUser.Id &&
                        x.IsActive,
                    cancellationToken: token).ConfigureAwait(false);

            if (alreadyBanned)
            {
                await Logger.LogAsync($"[Ban] Discord user {discordUser.Id} is already banned.").ConfigureAwait(false);

                return BanResult.AlreadyBanned;
            }

            var bannedByDiscordUser = await GetDiscordUserOrCreateAsync(db, bannedByDiscordUserId, token: token).ConfigureAwait(false);

            var bannedAt = DateTime.UtcNow;

            var ban = new Ban
            {
                DiscordUserId = discordUser.Id,
                Reason = reason,
                BannedByDiscordUserId = bannedByDiscordUser.Id,
                BannedAt = bannedAt,
                IsActive = true
            };

            foreach (var account in discordUser.MinecraftAccounts)
            {
                await UpdateAccountAsync(account, token).ConfigureAwait(false);
                ban.MinecraftAccounts.Add(account);
            }

            db.Bans.Add(ban);

            await db.SaveChangesAsync(token);

            if (discordUser.MinecraftAccounts.Count > 0)
            {
                await _banService.BanAsync(discordUser.MinecraftAccounts, reason).ConfigureAwait(false);

                var accountNames = string.Join(", ", discordUser.MinecraftAccounts.Select(x => x.Username));

                await Logger.LogAsync($"[Ban] Applied Minecraft bans for accounts [{accountNames}] belonging to Discord user {discordUser.Id}.").ConfigureAwait(false);
            }

            await Logger.LogAsync($"[Ban] Discord user {discordUser.Id} was banned by {bannedByDiscordUserId}. Affected Minecraft accounts: {discordUser.MinecraftAccounts.Count}.").ConfigureAwait(false);

            return BanResult.Success;
        }

        /// <summary>
        /// Marks a Discord user as inactive when they leave the Discord server
        /// and removes all active Minecraft accounts from the server whitelist.
        /// </summary>
        /// <param name="discordId">The Discord user ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns></returns>
        public async Task DiscordUserLeaveAsync(ulong discordId, CancellationToken token = default)
        {
            await Logger.LogAsync($"[DiscordLeave] Discord user left: DiscordId={discordId}").ConfigureAwait(false);
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var discordAccount = await GetDiscordUserAsync(db, discordId, x => x.Include(x => x.MinecraftAccounts), token);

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
                await UpdateAccountAsync(account, token).ConfigureAwait(false);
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
        /// <param name="minecraftUsername"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        public async Task<MinecraftAccount?> GetMinecraftAccountAsync(string minecraftUsername, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token);


            GetAccountOrCreateResult getAccountOrCreateResult = await GetAccountOrCreateAsync(
                db,
                minecraftUsername,
                x => x.Include(x => x.DiscordUser)
                    .Include(x => x.Bans),
                token).ConfigureAwait(false);
            return getAccountOrCreateResult.Account;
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

            var user = await GetDiscordUserOrCreateAsync(db, discordId, token: token).ConfigureAwait(false);

            if (user.IsActive == DiscordUserStatus.Inactive)
            {
                user.IsActive = DiscordUserStatus.Active;
                user.LeftAt = null;
            }

            try
            {
                GetAccountOrCreateResult getAccountOrCreateResult = await GetAccountOrCreateAsync(db, minecraftUsername, token: token).ConfigureAwait(false);

                var account = getAccountOrCreateResult.Account;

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

                var MinecraftAccountIsBanned = await db.Bans.FirstOrDefaultAsync(x => x.IsActive && x.MinecraftAccounts.Any(x => x.Uuid == account.Uuid), cancellationToken: token).ConfigureAwait(false);

                if (MinecraftAccountIsBanned != null)
                {
                    MinecraftAccountIsBanned.DiscordUserId = user.Id;

                    await db.SaveChangesAsync(token).ConfigureAwait(false);
                    await Logger.LogAsync($"[Registration] Registration rejected: Minecraft account is banned. MinecraftName={account.Username}").ConfigureAwait(false);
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
            catch (MinecraftPlayerNotFoundException)
            {
                await db.SaveChangesAsync(token).ConfigureAwait(false);
                await Logger.LogAsync($"[Registration] Account not found: DiscordId={discordId}, MinecraftName={minecraftUsername}").ConfigureAwait(false);
                return RegistrationResult.MinecraftAccountNotFound;
            }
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

                minecraftAccount = accountResult.TryGetMinecraftAccount();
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

            bool wasActive = minecraftAccount.RemovedAt == null;

            minecraftAccount.SetDiscordUser(null);
            minecraftAccount.RemovedAt = DateTime.UtcNow;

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
        private async Task<GetAccountOrCreateResult> GetAccountOrCreateAsync(
            BotDbContext db,
            string minecraftUsername,
            Func<IQueryable<MinecraftAccount>, IQueryable<MinecraftAccount>>? includes = null,
            CancellationToken token = default)
        {
            var result = await GetAccountAsync(db, minecraftUsername, true, includes, token).ConfigureAwait(false);

            return result switch
            {
                AccountAndProfile(var account, _) => new(account, AccountStatus.Found),
                AccountOnly(var account) => new(account, AccountStatus.Found),
                ProfileOnly(var profile) => new(CreateAccount(db, profile), AccountStatus.Created),
                null => throw new NullReferenceException(nameof(result)),
                _ => throw new InvalidOperationException("Unknown result type.")
            };
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="minecraftUuid"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        private async Task<GetAccountOrCreateResult> GetAccountOrCreateAsync(
            BotDbContext db,
            Guid minecraftUuid,
            Func<IQueryable<MinecraftAccount>, IQueryable<MinecraftAccount>>? includes = null,
            CancellationToken token = default)
        {
            var result = await GetAccountAsync(db, minecraftUuid, true, includes, token).ConfigureAwait(false);

            return result switch
            {
                AccountAndProfile(var account, _) => new(account, AccountStatus.Found),
                AccountOnly(var account) => new(account, AccountStatus.Found),
                ProfileOnly(var profile) => new(CreateAccount(db, profile), AccountStatus.Created),
                null => throw new NullReferenceException(nameof(result)),
                _ => throw new InvalidOperationException("Unknown result type.")
            };
        }

        public enum AccountStatus
        {
            Found,
            Created
        }

        public readonly record struct GetAccountOrCreateResult(
            MinecraftAccount Account,
            AccountStatus Status);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="db"></param>
        /// <param name="minecraftUsername"></param>
        /// <param name="update"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        private async Task<MinecraftAccountResult> GetAccountAsync(
            BotDbContext db,
            string minecraftUsername,
            bool update = false,
            Func<IQueryable<MinecraftAccount>, IQueryable<MinecraftAccount>>? includes = null,
            CancellationToken token = default)
        {
            var account = await GetAccountDBAsync(db, minecraftUsername, includes, token).ConfigureAwait(false);

            if (account != null)
            {
                return new AccountOnly(account);
            }

            // Get Profile from Mojang
            var profile = (await _profileService.GetProfileAsync(minecraftUsername, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(minecraftUsername);

            account = await GetAccountDBAsync(db, profile.Uuid, includes, token).ConfigureAwait(false);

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


        private async Task<MinecraftAccountResult> GetAccountAsync(
            BotDbContext db,
            Guid minecraftUuid,
            bool update, Func<IQueryable<MinecraftAccount>, IQueryable<MinecraftAccount>>? includes = null,
            CancellationToken token = default)
        {
            var account = await GetAccountDBAsync(db, minecraftUuid, includes, token).ConfigureAwait(false);

            MinecraftProfile profile;

            if (account != null)
            {
                if (update)
                {
                    // Get Profile from Mojang
                    profile = (await _profileService.GetProfileAsync(minecraftUuid, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(minecraftUuid);

                    if (account.RemovedAt != null)
                    {
                        UpdateAccount(account, profile);
                    }

                    return new AccountAndProfile(account, profile);
                }
                return new AccountOnly(account);
            }
            // Get Profile from Mojang
            profile = (await _profileService.GetProfileAsync(minecraftUuid, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(minecraftUuid);


            return new ProfileOnly(profile);
        }

        public abstract record MinecraftAccountResult
        {
            public MinecraftAccount? TryGetMinecraftAccount() => this switch
            {
                AccountAndProfile(var account, _) => account,
                AccountOnly(var account) => account,
                _ => null
            };
        }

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
        /// <param name="account"></param>
        /// <exception cref="NotImplementedException"></exception>
        private async Task UpdateAccountAsync(MinecraftAccount account, CancellationToken token = default)
        {
            var profile = await _profileService.GetProfileAsync(account.Uuid, token).ConfigureAwait(false);

            if (profile == null)
            {
                //Should never happen
                return;
            }

            UpdateAccount(account, profile);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="account"></param>
        /// <param name="profile"></param>
        private static void UpdateAccount(MinecraftAccount account, MinecraftProfile profile)
        {
            account.Username = profile.Name;
        }

        private static MinecraftAccount CreateAccount(BotDbContext db, MinecraftProfile minecraftProfile)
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

        private static async Task<MinecraftAccount?> GetAccountDBAsync(
            BotDbContext db,
            Guid uuid,
            Func<IQueryable<MinecraftAccount>, IQueryable<MinecraftAccount>>? includes = null,
            CancellationToken token = default)
        {
            IQueryable<MinecraftAccount> query = db.MinecraftAccounts;

            if (includes != null)
                query = includes(query);

            return await query
                .FirstOrDefaultAsync(x => x.Uuid == uuid, cancellationToken: token)
                .ConfigureAwait(false);
        }

        private static async Task<MinecraftAccount?> GetAccountDBAsync(
            BotDbContext db,
            string name,
            Func<IQueryable<MinecraftAccount>, IQueryable<MinecraftAccount>>? includes = null,
            CancellationToken token = default)
        {
            IQueryable<MinecraftAccount> query = db.MinecraftAccounts;

            if (includes != null)
                query = includes(query);

            return await query
                .FirstOrDefaultAsync(x => x.Username == name, cancellationToken: token)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Get or create Discord account in DB
        /// </summary>
        /// <param name="db"></param>
        /// <param name="id"></param>
        /// <param name="includes"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        private static async Task<DiscordUser> GetDiscordUserOrCreateAsync(
            BotDbContext db,
            ulong id,
            Func<IQueryable<DiscordUser>, IQueryable<DiscordUser>>? includes = null,
            CancellationToken token = default)
        {
            DiscordUser? discordAccount = await GetDiscordUserAsync(db, id, includes, token).ConfigureAwait(false);

            if (discordAccount != null)
            {
                return discordAccount;
            }

            var newUser = new DiscordUser
            {
                Id = id,
                JoinedAt = DateTime.UtcNow,
                IsActive = DiscordUserStatus.Active,
            };

            var entry = db.DiscordUsers.Add(newUser);
            return entry.Entity;
        }

        /// <summary>
        /// Get Discord account in DB
        /// </summary>
        /// <param name="db"></param>
        /// <param name="id"></param>
        /// <param name="includes"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        private static async Task<DiscordUser?> GetDiscordUserAsync(
            BotDbContext db,
            ulong id,
            Func<IQueryable<DiscordUser>, IQueryable<DiscordUser>>? includes = null,
            CancellationToken token = default)
        {
            IQueryable<DiscordUser> query = db.DiscordUsers;

            if (includes != null)
                query = includes(query);

            return await query.FirstOrDefaultAsync(x => x.Id == id, token).ConfigureAwait(false);
        }
    }

    public enum RegistrationResult
    {
        Success,
        MinecraftAccountNotFound,
        AlreadyRegistered,
        RegisteredToOtherDiscordUser,
        MinecraftAccountBanned,
        RegisteredButBanned
    }
    public enum BanResult
    {
        Success,
        AlreadyBanned,
        MinecraftAccountNotFound
    }
}
