using Microsoft.Extensions.DependencyInjection;
using MinecraftDiscordBot.Services;
using MinecraftDiscordBot.Test.Extentions;
using MinecraftDiscordBot.Test.TestClasses;

namespace MinecraftDiscordBot.Test.Tests
{
    [TestClass]
    public class BanTest
    {
        internal const int seed = BaseTest.seed;
        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public async Task BanDiscordAsyncTestMethod()
        {
            using var app = await BaseTest.BaseTestMethod(TestContext);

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

            Assert.IsNull(account.DiscordUser?.LeftAt);

            //Ban DiscordUser Success

            ulong byDiscordId = random.NextUInt64();

            var banResult = await minecraftAccountService.BanDiscordAsync(discordId, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            //Ban DiscordUser AlreadyBanned
            banResult = await minecraftAccountService.BanDiscordAsync(discordId, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.AlreadyBanned, banResult);
        }

        [TestMethod]
        public async Task BanMinecraftAsyncTestMethod()
        {
            using var app = await BaseTest.BaseTestMethod(TestContext);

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

            Assert.IsNull(account.DiscordUser?.LeftAt);

            //Ban DiscordUser Success

            ulong byDiscordId = random.NextUInt64();

            var banResult = await minecraftAccountService.BanMinecraftAsync(username, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            //Ban DiscordUser through MinecraftAccount AlreadyBanned
            banResult = await minecraftAccountService.BanMinecraftAsync(username, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.AlreadyBanned, banResult);


            //Ban DiscordUser through MinecraftAccount AlreadyBanned
            banResult = await minecraftAccountService.BanMinecraftAsync("", "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.MinecraftAccountNotFound, banResult);

            var username2 = testMinecraftProfileService.GenerateRandomName();

            //Ban MinecraftAccount Success

            banResult = await minecraftAccountService.BanMinecraftAsync(username2, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            //Ban MinecraftAccount AlreadyBanned
            banResult = await minecraftAccountService.BanMinecraftAsync(username2, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.AlreadyBanned, banResult);
        }

        [TestMethod]
        public async Task BanUuidAsyncTestMethod()
        {
            using var app = await BaseTest.BaseTestMethod(TestContext);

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

            Assert.IsNull(account.DiscordUser?.LeftAt);

            //Ban DiscordUser through MinecraftAccount Success

            ulong byDiscordId = random.NextUInt64();

            var uuid = account.Uuid;

            var banResult = await minecraftAccountService.BanUuidAsync(uuid, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            //Ban DiscordUser through MinecraftAccount AlreadyBanned
            banResult = await minecraftAccountService.BanUuidAsync(uuid, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.AlreadyBanned, banResult);


            //Ban DiscordUser through MinecraftAccount AlreadyBanned
            banResult = await minecraftAccountService.BanUuidAsync(Guid.Empty, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.MinecraftAccountNotFound, banResult);

            var uuid2 = Guid.CreateVersion7();

            //Ban MinecraftAccount Success

            banResult = await minecraftAccountService.BanUuidAsync(uuid2, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.Success, banResult);

            //Ban MinecraftAccount AlreadyBanned
            banResult = await minecraftAccountService.BanUuidAsync(uuid2, "Test", byDiscordId, TestContext.CancellationToken);

            Assert.AreEqual(BanResult.AlreadyBanned, banResult);
        }
    }
}
