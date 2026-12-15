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

        public async Task<RegistrationResult> AddAsync(ulong discordId, string name, CancellationToken token = default)
        {
            await Logger.LogAsync($"[Registration] Registration attempt: DiscordId={discordId}, MinecraftName={name}").ConfigureAwait(false);

            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var user = await GetUserAsync(db, discordId, token).ConfigureAwait(false);
            MinecraftAccount account;
            try
            {
                account = await GetAccountAsync(db, name, token).ConfigureAwait(false);
            }
            catch (MinecraftPlayerNotFoundException)
            {
                await db.SaveChangesAsync(token).ConfigureAwait(false);
                await Logger.LogAsync($"[Registration] Account not found: DiscordId={discordId}, MinecraftName={name}").ConfigureAwait(false);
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
        /// 
        /// </summary>
        /// <param name="name"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        private async Task<MinecraftAccount> GetAccountAsync(BotDbContext db, string name, CancellationToken token = default)
        {
            var account = await GetAccountDBAsync(db, name, token).ConfigureAwait(false);

            if (account != null)
            {
                return account;
            }

            // Get Profile from Mojang
            var profile = (await _profileService.GetProfileAsync(name, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(name);

            account = await GetAccountDBAsync(db, profile.Uuid, token).ConfigureAwait(false);

            if (account != null)
            {
                if (account.RemovedAt != null)
                {
                    account = await UpdateAccountAsync(db, profile, token);
                }

                return account;
            }

            return await CreateAccountAsync(db, profile, token).ConfigureAwait(false);
        }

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

        private static async Task<MinecraftAccount> UpdateAccountAsync(BotDbContext db, MinecraftProfile profile, CancellationToken token = default)
        {
            var existingAccount = await db.MinecraftAccounts
                .FirstAsync(x => x.Uuid == profile.Uuid, cancellationToken: token).ConfigureAwait(false);

            existingAccount.Username = profile.Name;

            return existingAccount;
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
