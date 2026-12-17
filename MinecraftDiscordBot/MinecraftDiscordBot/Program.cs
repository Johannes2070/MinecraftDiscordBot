using Discord;
using Discord.Interactions;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Database;
using MinecraftDiscordBot.Discord;
using MinecraftDiscordBot.Discord.Commands;
using MinecraftDiscordBot.Discord.Events;
using MinecraftDiscordBot.Discord.Services;
using MinecraftDiscordBot.Services;
using System.Text.Json;

internal class Program
{
    private static async Task Main(string[] args)
    {
        string homeDirectory = Environment.GetEnvironmentVariable("APP_DATA_DIR") ?? Path.Combine(
            Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "MinecraftDiscordBot"
            );

        string dataDirectory = homeDirectory + "/data";

        Directory.CreateDirectory(dataDirectory);

        string settingsFile = homeDirectory + "/appsettings.json";

        if (!File.Exists(settingsFile))
        {
            var defaultConfiguration = new DefaultConfiguration
            {
                Bot = new BotConfiguration()
            };

            var json = JsonSerializer.Serialize(
                defaultConfiguration,
                BotJsonContext.Default.DefaultConfiguration);

            await File.WriteAllTextAsync(settingsFile, json);

            Console.WriteLine(
                $"Configuration file '{settingsFile}' was created.");
        }

        var builder = Host.CreateApplicationBuilder(args);


        builder.Configuration
            .SetBasePath(homeDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

        // Configuration
        builder.Services
            .AddOptions<BotConfiguration>()
            .Bind(builder.Configuration.GetSection("Bot"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Database
        builder.Services.AddDbContextFactory<BotDbContext>(options =>
            options.UseSqlite("Data Source=" + dataDirectory + "/bot.db"));

        // Start Discord Bot
        builder.Services.AddSingleton<DiscordSocketClient>(_ =>
            new DiscordSocketClient(new DiscordSocketConfig
            {
                GatewayIntents =
                    GatewayIntents.Guilds |
                    GatewayIntents.GuildMembers
            }));


        builder.Services.AddSingleton<DiscordRestClient>(sp =>
            sp.GetRequiredService<DiscordSocketClient>().Rest);

        builder.Services.AddSingleton<InteractionService>();

        // Commands
        builder.Services.AddSingleton<MinecraftCommands>();
        builder.Services.AddSingleton<BanCommands>();
        builder.Services.AddSingleton<PardonCommands>();


        // Events
        builder.Services.AddSingleton<MemberEvents>();

        // Bot
        builder.Services.AddHostedService<DiscordBot>();

        builder.Services.AddHttpClient<MinecraftProfileService>(client =>
        {
            client.BaseAddress = new Uri("https://api.mojang.com/");
        });

        builder.Services.AddSingleton<IMinecraftProfileService>(sp =>
            sp.GetRequiredService<MinecraftProfileService>());

        builder.Services.AddSingleton<MinecraftAccountService>();

        // Add Interface Services
        builder.Services.AddSingleton<DiscordMinecraftService>();

        builder.Services.AddSingleton<IWhitelistService>(sp =>
            sp.GetRequiredService<DiscordMinecraftService>());

        builder.Services.AddSingleton<IBanService>(sp =>
            sp.GetRequiredService<DiscordMinecraftService>());

        builder.Services.AddSingleton<IPardonService>(sp =>
            sp.GetRequiredService<DiscordMinecraftService>());


        var app = builder.Build();

        // Apply database migrations
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var factory = scope.ServiceProvider
                .GetRequiredService<IDbContextFactory<BotDbContext>>();

            await using var dbContext = await factory.CreateDbContextAsync();

            await dbContext.Database.MigrateAsync();
        }

        try
        {
            await app.RunAsync();
        }
        catch (OptionsValidationException ex)
        {
            Console.Error.WriteLine("Configuration validation failed:");

            foreach (var failure in ex.Failures)
            {
                Console.Error.WriteLine($"- {failure}");
            }

            Environment.ExitCode = 1;
        }
    }
}