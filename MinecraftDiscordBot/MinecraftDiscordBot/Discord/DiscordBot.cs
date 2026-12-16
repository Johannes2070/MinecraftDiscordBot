using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Discord.Events;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Discord
{
    public class DiscordBot : IHostedService
    {
        private readonly DiscordSocketClient _client;
        private readonly BotConfiguration _configuration;
        private readonly IServiceProvider _services;
        private readonly InteractionService _interactions;

        public DiscordBot(
            DiscordSocketClient client,
            IOptions<BotConfiguration> configuration,
            IServiceProvider services,
            InteractionService interactions,
            MemberEvents memberEvents)
        {
            _ = memberEvents;

            _client = client;
            _configuration = configuration.Value;

            _interactions = interactions;
            _services = services;

            _client.Log += Logger.LogAsync;
            _client.InteractionCreated += HandleInteractionAsync;

            _client.Ready += RegisterCommandsAsync;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await _interactions.AddModulesAsync(
                typeof(DiscordBot).Assembly,
                _services);

            await _client.LoginAsync(TokenType.Bot, _configuration.Token);
            await _client.StartAsync();
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            await _client.LogoutAsync();
            await _client.StopAsync();
        }

        private async Task HandleInteractionAsync(SocketInteraction interaction)
        {
            var context = new SocketInteractionContext(
                _client,
                interaction);

            var result = await _interactions.ExecuteCommandAsync(
                context,
                _services);

            if (!result.IsSuccess)
            {
                await Logger.LogAsync(
                    new LogMessage(
                        LogSeverity.Error,
                        "Interactions",
                        $"Command execution failed: {result.ErrorReason}"));
            }
        }

        private async Task RegisterCommandsAsync()
        {
            foreach (var guild in _client.Guilds)
            {
                await _interactions.RegisterCommandsToGuildAsync(
                    guild.Id);
            }
            Console.WriteLine("BOT_READY");
        }
    }
}
