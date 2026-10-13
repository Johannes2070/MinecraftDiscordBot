using Microsoft.EntityFrameworkCore;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Exceptions;
using MinecraftDiscordBot.Models;
using Newtonsoft.Json.Linq;

namespace MinecraftDiscordBot.Services
{
    public class MinecraftAccountService
    {
        private readonly IDbContextFactory<BotDbContext> _dbFactory;
        private readonly MinecraftProfileService _profileService;
        public MinecraftAccountService(
            IDbContextFactory<BotDbContext> dbContextFactory,
            MinecraftProfileService profileService)
        {
            _dbFactory = dbContextFactory;
            _profileService = profileService;
        }

        public async Task AddAsync(ulong discordId, string name)
        {

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="name"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="MinecraftPlayerNotFoundException"></exception>
        public async Task<MinecraftAccount> GetAccountAsync(string name, CancellationToken token = default)
        {
            var account = await GetAccountDBAsync(name, token).ConfigureAwait(false);

            if (account != null)
            {
                return account;
            }

            // Get Profile from Mojang
            var profile = (await _profileService.GetProfileAsync(name, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(name);

            account = await GetAccountDBAsync(profile.Uuid, token).ConfigureAwait(false);

            if (account != null)
            {
                if(account.RemovedAt != null)
                {
                    account = await UpdateAccountAsync(profile, token);
                }

                return account;
            }

            return await CreateAccountAsync(profile, token).ConfigureAwait(false);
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
            var account = await GetAccountDBAsync(uuid, token).ConfigureAwait(false);
            if (account != null)
            {
                return account;
            }

            // Get Profile from Mojang
            var profile = (await _profileService.GetProfileAsync(uuid, token).ConfigureAwait(false)) ?? throw new MinecraftPlayerNotFoundException(uuid);

            return await CreateAccountAsync(profile, token).ConfigureAwait(false);
        }

        private async Task<MinecraftAccount> UpdateAccountAsync(MinecraftProfile profile, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);


            var existingAccount = await db.MinecraftAccounts
                .FirstAsync(x => x.Uuid == profile.Uuid, cancellationToken: token).ConfigureAwait(false);

            existingAccount.Username = profile.Name;

            return existingAccount;
        }

        private async Task<MinecraftAccount> CreateAccountAsync(MinecraftProfile minecraftProfile, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            MinecraftAccount account = new()
            {
                Username = minecraftProfile.Name,
                Uuid = minecraftProfile.Uuid,
                RegisteredAt = DateTime.UtcNow,
            };

            var entity = db.MinecraftAccounts.Add(account);

            await db.SaveChangesAsync(token).ConfigureAwait(false);

            return entity.Entity;
        }

        private async Task<MinecraftAccount?> GetAccountDBAsync(Guid uuid, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var existingAccount = await db.MinecraftAccounts
                .FirstOrDefaultAsync(x => x.Uuid == uuid, cancellationToken: token).ConfigureAwait(false);

            return existingAccount;
        }

        private async Task<MinecraftAccount?> GetAccountDBAsync(string name, CancellationToken token = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(token).ConfigureAwait(false);

            var existingAccount = await db.MinecraftAccounts
                .FirstOrDefaultAsync(x => x.Username == name, cancellationToken: token).ConfigureAwait(false);

            return existingAccount;
        }
    }
}
