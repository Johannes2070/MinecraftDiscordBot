using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Services;
using MinecraftDiscordBot.Test.Extentions;
using MinecraftDiscordBot.Test.TestClasses;

namespace MinecraftDiscordBot.Test.Tests
{
    [TestClass]
    public sealed class WhitelistTest
    {
        internal const int seed = BaseTest.seed;
        public TestContext TestContext { get; set; } = null!;

        public static async Task<IHost> BaseTestMethod(TestContext testContext)
        {
            string databasePath = Path.Combine(testContext.TestTempDirectory!, "data");

            _ = Directory.CreateDirectory(databasePath);

            var builder = Host.CreateApplicationBuilder();

            builder.Logging.ClearProviders();

            var databaseFile = Path.Combine(databasePath, "bot.db");

            // Database
            builder.Services.AddDbContextFactory<BotDbContext>(options =>
                options.UseSqlite($"Data Source={databaseFile}"));

            builder.Services.AddSingleton<TestMinecraftProfileService>();

            builder.Services.AddSingleton<IMinecraftProfileService>(sp =>
                sp.GetRequiredService<TestMinecraftProfileService>());

            builder.Services.AddSingleton<MinecraftAccountService>();

            // Add Interface Services
            builder.Services.AddSingleton<TestMinecarftService>();

            builder.Services.AddSingleton<IWhitelistService>(sp =>
                sp.GetRequiredService<TestMinecarftService>());

            builder.Services.AddSingleton<IBanService>(sp =>
                sp.GetRequiredService<TestMinecarftService>());

            builder.Services.AddSingleton<IPardonService>(sp =>
                sp.GetRequiredService<TestMinecarftService>());

            var app = builder.Build();
            // Apply database migrations
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var factory = scope.ServiceProvider
                    .GetRequiredService<IDbContextFactory<BotDbContext>>();

                await using var dbContext = await factory.CreateDbContextAsync(testContext.CancellationToken);

                await dbContext.Database.MigrateAsync(testContext.CancellationToken);
            }

            return app;
        }

        [TestMethod]
        public async Task WhitelistTestMethod1()
        {
            using var app = await BaseTestMethod(TestContext);

            TestMinecarftService testMinecarftService = app.Services.GetRequiredService<TestMinecarftService>();

            TestMinecraftProfileService testMinecraftProfileService = app.Services.GetRequiredService<TestMinecraftProfileService>();

            MinecraftAccountService minecraftAccountService = app.Services.GetRequiredService<MinecraftAccountService>();

            Random random = new(seed);

            //Test Add Success
            var username = testMinecraftProfileService.GenerateRandomName();

            ulong discordId = random.NextUInt64();

            var registrationResult = await minecraftAccountService.AddAsync(discordId, username, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.Success, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out var result))
            {
                Assert.AreEqual(TestMinecraftServiceActions.AddWhitelist, result.Action);
            }
            else
            {
                Assert.Fail();
            }

            var account = await minecraftAccountService.GetMinecraftAccountAsync(username, TestContext.CancellationToken);

            Assert.IsNotNull(account);

            Assert.IsNull(account.RemovedAt);

            Assert.AreEqual(discordId, account.DiscordUserId);

            //Test Add AlreadyRegistered
            registrationResult = await minecraftAccountService.AddAsync(discordId, username, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.AlreadyRegistered, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out _))
            {
                Assert.Fail();
            }

            //Test Add MinecraftAccountNotFound
            registrationResult = await minecraftAccountService.AddAsync(discordId, string.Empty, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.MinecraftAccountNotFound, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out result))
            {
                Assert.Fail();
            }

            //Test Add RegisteredToOtherDiscordUser
            ulong discordId2 = random.NextUInt64();

            registrationResult = await minecraftAccountService.AddAsync(discordId2, username, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.RegisteredToOtherDiscordUser, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out result))
            {
                Assert.Fail();
            }
        }

        [TestMethod]
        public async Task WhitelistTestMethod2()
        {
            using var app = await BaseTestMethod(TestContext);

            TestMinecarftService testMinecarftService = app.Services.GetRequiredService<TestMinecarftService>();

            TestMinecraftProfileService testMinecraftProfileService = app.Services.GetRequiredService<TestMinecraftProfileService>();

            MinecraftAccountService minecraftAccountService = app.Services.GetRequiredService<MinecraftAccountService>();

            Random random = new(seed);

            //Test Add MinecraftAccountBanned
            var username = testMinecraftProfileService.GenerateRandomName();

            ulong discordId = random.NextUInt64();

            var banResult = await minecraftAccountService.BanMinecraftAsync(username, "Test", discordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            if (testMinecarftService.Actions.TryDequeue(out var result))
            {
                Assert.AreEqual(TestMinecraftServiceActions.Ban, result.Action);
                Assert.AreEqual(username, result.Account.Username);
                Assert.IsNull(result.Account.DiscordUserId);
                Assert.IsNotNull(result.Account.RemovedAt);
            }
            else
            {
                Assert.Fail();
            }

            ulong discordId2 = random.NextUInt64();

            var registrationResult = await minecraftAccountService.AddAsync(discordId2, username, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.MinecraftAccountBanned, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out result))
            {
                Assert.Fail();
            }

            var account = await minecraftAccountService.GetMinecraftAccountAsync(username, TestContext.CancellationToken);

            Assert.IsNotNull(account);

            Assert.IsNotNull(account.RemovedAt);

            Assert.AreEqual(discordId2, account.DiscordUserId);
        }

        [TestMethod]
        public async Task WhitelistTestMethod3()
        {
            using var app = await BaseTestMethod(TestContext);

            TestMinecarftService testMinecarftService = app.Services.GetRequiredService<TestMinecarftService>();

            TestMinecraftProfileService testMinecraftProfileService = app.Services.GetRequiredService<TestMinecraftProfileService>();

            MinecraftAccountService minecraftAccountService = app.Services.GetRequiredService<MinecraftAccountService>();

            Random random = new(seed);

            //Test Add RegisteredButBanned
            var username = testMinecraftProfileService.GenerateRandomName();

            ulong discordId = random.NextUInt64();
            ulong discordId2 = random.NextUInt64();

            var banResult = await minecraftAccountService.BanDiscordAsync(discordId2, "Test", discordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            if (testMinecarftService.Actions.TryDequeue(out var result))
            {
                Assert.Fail();
            }

            var registrationResult = await minecraftAccountService.AddAsync(discordId2, username, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.RegisteredButBanned, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out result))
            {
                Assert.Fail();
            }

            var account = await minecraftAccountService.GetMinecraftAccountAsync(username, TestContext.CancellationToken);

            Assert.IsNotNull(account);

            Assert.IsNotNull(account.RemovedAt);

            Assert.AreEqual(discordId2, account.DiscordUserId);
        }
    }
}
