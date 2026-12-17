using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Services;
using MinecraftDiscordBot.Test.TestClasses;

namespace MinecraftDiscordBot.Test
{
    [TestClass]
    public sealed class TestMinecraftAccountService
    {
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

            using (var app = builder.Build())
            {
                // Apply database migrations
                await using (var scope = app.Services.CreateAsyncScope())
                {
                    var factory = scope.ServiceProvider
                        .GetRequiredService<IDbContextFactory<BotDbContext>>();

                    await using var dbContext = await factory.CreateDbContextAsync(TestContext.CancellationToken);

                    await dbContext.Database.MigrateAsync(TestContext.CancellationToken);
                }

                minecraftAccountService = app.Services.GetRequiredService<MinecraftAccountService>();
            }
        }
    }
}
