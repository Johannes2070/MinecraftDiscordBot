using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Services;
using MinecraftDiscordBot.Test.TestClasses;

namespace MinecraftDiscordBot.Test.Tests
{
    [TestClass]
    public sealed class BaseTest
    {
        internal const int seed = 149148832;
        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public async Task BaseTestMethod()
        {
            string databasePath = Path.Combine(TestContext.TestTempDirectory!, "data");

            _ = Directory.CreateDirectory(databasePath);

            var builder = Host.CreateApplicationBuilder();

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

            MinecraftAccountService minecraftAccountService;

            TestMinecarftService testMinecarftService;

            TestMinecraftProfileService testMinecraftProfileService;

            using var app = builder.Build();
            // Apply database migrations
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var factory = scope.ServiceProvider
                    .GetRequiredService<IDbContextFactory<BotDbContext>>();

                await using var dbContext = await factory.CreateDbContextAsync(TestContext.CancellationToken);

                await dbContext.Database.MigrateAsync(TestContext.CancellationToken);
            }

            testMinecarftService = app.Services.GetRequiredService<TestMinecarftService>();

            testMinecraftProfileService = app.Services.GetRequiredService<TestMinecraftProfileService>();

            minecraftAccountService = app.Services.GetRequiredService<MinecraftAccountService>();

            Random random = new(seed);
        }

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
    }
}
