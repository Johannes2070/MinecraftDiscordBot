using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Discord.Commands
{
    [Group("ban", "Bannt Minecraft Accounts")]
    public class BanCommands : InteractionModuleBase<SocketInteractionContext>
    {
        private readonly BotConfiguration _configuration;
        private readonly MinecraftAccountService _minecraftAccountService;

        public BanCommands(
            IOptions<BotConfiguration> configuration,
            MinecraftAccountService minecraftAccountService)
        {
            _configuration = configuration.Value;
            _minecraftAccountService = minecraftAccountService;
        }

        [SlashCommand("discord", "Bans a Discord user.")]
        public async Task BanDiscord(
            [Summary("user", "The Discord user to ban.")]
            IUser user,
            [Summary("reason", "The reason for the ban.")]
            string reason)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            try
            {
                var result = await _minecraftAccountService.BanDiscordAsync(
                    user.Id,
                    reason,
                    Context.User.Id);

                await RespondBanResultAsync(result, $"Discord user {user.Username}");
            }
            catch (Exception ex)
            {
                await Logger.LogAsync(ex);
                await FollowupAsync(
                    "An unexpected error occurred while banning the Discord user.",
                    ephemeral: true);
            }
        }


        [SlashCommand("minecraft", "Bans a Minecraft account and its Discord owner.")]
        public async Task BanMinecraft(
            [Summary("name", "The Minecraft username.")]
            string name,
            [Summary("reason", "The reason for the ban.")]
            string reason)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            try
            {
                var result = await _minecraftAccountService.BanMinecraftAsync(
                    name,
                    reason,
                    Context.User.Id);

                await RespondBanResultAsync(result, $"Minecraft account {name}");
            }
            catch (Exception ex)
            {
                await Logger.LogAsync(ex);
                await FollowupAsync(
                    "An unexpected error occurred while banning the Minecraft account.",
                    ephemeral: true);
            }
        }


        [SlashCommand("uuid", "Bans a Minecraft account by UUID.")]
        public async Task BanUuid(
            [Summary("uuid", "The Minecraft UUID.")]
            string uuid,
            [Summary("reason", "The reason for the ban.")]
             string reason)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            if (!Guid.TryParse(uuid, out var parsedUuid))
            {
                await FollowupAsync(
                    $"`{uuid}` is not a valid UUID.",
                    ephemeral: true);
                return;
            }

            try
            {
                var result = await _minecraftAccountService.BanUuidAsync(
                    parsedUuid,
                    reason,
                    Context.User.Id);

                await RespondBanResultAsync(result, $"Minecraft UUID {parsedUuid}");
            }
            catch (Exception ex)
            {
                await Logger.LogAsync(ex);
                await FollowupAsync(
                    "An unexpected error occurred while banning the Minecraft account.",
                    ephemeral: true);
            }
        }
        private async Task RespondBanResultAsync(BanResult result, string target)
        {
            string response = result switch
            {
                BanResult.Success =>
                    $"{target} was successfully banned.",

                BanResult.AlreadyBanned =>
                    $"{target} is already banned.",

                BanResult.MinecraftAccountNotFound =>
                    $"{target} could not be found.",

                _ =>
                    "An unknown error occurred while processing the ban."
            };

            await FollowupAsync(response, ephemeral: true);
        }

        private bool IsModerationChannel()
        {
            return Context.Channel.Id == _configuration.ModerationChannelId;
        }
    }
}
