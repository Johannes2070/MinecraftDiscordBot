using Microsoft.Extensions.DependencyInjection;
using MinecraftDiscordBot.Services;
using MinecraftDiscordBot.Test.Extentions;
using MinecraftDiscordBot.Test.TestClasses;

namespace MinecraftDiscordBot.Test.Tests
{
    [TestClass]
    public sealed class LeaveTest
    {
        internal const int seed = BaseTest.seed;
        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public async Task LeaveTestMethod1()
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

            //Test Leave

            await minecraftAccountService.DiscordUserLeaveAsync(discordId, TestContext.CancellationToken);

            if (testMinecarftService.Actions.TryDequeue(out result))
            {
                Assert.AreEqual(TestMinecraftServiceActions.RemoveWhitelist, result.Action);
            }
            else
            {
                Assert.Fail();
            }

            account = await minecraftAccountService.GetMinecraftAccountAsync(username, TestContext.CancellationToken);

            Assert.IsNotNull(account);

            Assert.IsNotNull(account.RemovedAt);

            Assert.AreEqual(discordId, account.DiscordUserId);

            Assert.AreEqual(Models.DiscordUserStatus.Inactive, account.DiscordUser?.IsActive);

            Assert.IsNotNull(account.DiscordUser?.LeftAt);

            //Test Add Success

            registrationResult = await minecraftAccountService.AddAsync(discordId, username, TestContext.CancellationToken);

            Assert.AreEqual(RegistrationResult.Success, registrationResult);

            if (testMinecarftService.Actions.TryDequeue(out result))
            {
                Assert.AreEqual(TestMinecraftServiceActions.AddWhitelist, result.Action);
            }
            else
            {
                Assert.Fail();
            }

            account = await minecraftAccountService.GetMinecraftAccountAsync(username, TestContext.CancellationToken);

            Assert.IsNotNull(account);

            Assert.IsNull(account.RemovedAt);

            Assert.AreEqual(discordId, account.DiscordUserId);

            Assert.IsNull(account.DiscordUser?.LeftAt);

            Assert.AreEqual(Models.DiscordUserStatus.Active, account.DiscordUser?.IsActive);

            //Test Leave nonExist

            ulong discordId2 = random.NextUInt64();
            await minecraftAccountService.DiscordUserLeaveAsync(discordId2, TestContext.CancellationToken);
        }
    }
}
