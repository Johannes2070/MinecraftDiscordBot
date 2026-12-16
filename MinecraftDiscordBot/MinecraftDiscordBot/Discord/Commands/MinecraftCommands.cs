using Discord.Interactions;
using Microsoft.Extensions.Options;
using MinecraftDiscordBot.Configuration;
using MinecraftDiscordBot.Services;
using System.Text;

namespace MinecraftDiscordBot.Discord.Commands
{
    [Group("minecraft", "Minecraft account management")]
    public class MinecraftCommands : InteractionModuleBase<SocketInteractionContext>
    {
        private readonly BotConfiguration _configuration;
        private readonly MinecraftAccountService _minecraftAccountService;

        public MinecraftCommands(
            IOptions<BotConfiguration> configuration,
            MinecraftAccountService minecraftAccountService)
        {
            _configuration = configuration.Value;
            _minecraftAccountService = minecraftAccountService;
        }

        [SlashCommand("add", "Register a Minecraft account.")]
        public async Task Add(string name)
        {
            await DeferAsync(ephemeral: true);

            try
            {
                var result = await _minecraftAccountService.AddAsync(Context.User.Id, name);
                string answer = result switch
                {
                    RegistrationResult.Success =>
                        $"Dein Minecraft-Account **{name}** wurde erfolgreich registriert und zur Whitelist hinzugefügt!",

                    RegistrationResult.RegisteredButBanned =>
                        $"Dein Minecraft-Account **{name}** wurde registriert. Da dein Discord-Account jedoch gesperrt ist, erhältst du aktuell keinen Zugang zum Minecraft-Server.",

                    RegistrationResult.AlreadyRegistered =>
                        $"Dein Minecraft-Account **{name}** ist bereits registriert.",

                    RegistrationResult.MinecraftAccountNotFound =>
                        $"Der Minecraft-Account **{name}** konnte nicht gefunden werden. Bitte überprüfe deinen Minecraft-Benutzernamen.",

                    RegistrationResult.RegisteredToOtherDiscordUser =>
                        $"Der Minecraft-Account **{name}** ist bereits mit einem anderen Discord-Account verknüpft.",

                    RegistrationResult.MinecraftAccountBanned =>
                        $"Der Minecraft-Account **{name}** ist vom Minecraft-Server ausgeschlossen und ist bereits registriert.",

                    _ => "Bei der Registrierung ist ein unbekannter Fehler aufgetreten."
                };
                await FollowupAsync(
                        answer,
                        ephemeral: true);
            }
            catch (Exception ex)
            {
                await Logger.LogAsync(ex);
                await FollowupAsync(
                        "Bei der Registrierung ist ein unbekannter Fehler aufgetreten.",
                        ephemeral: true);
            }
        }

        [SlashCommand("remove", "Remove a Minecraft account.")]
        public async Task Remove(string name)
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
                if (await _minecraftAccountService.RemoveAsync(name))
                {
                    await FollowupAsync(
                        $"No active Minecraft account with the name `{name}` was found.",
                        ephemeral: true);
                }
                else
                {
                    await FollowupAsync($"Minecraft account `{name}` was removed from the whitelist.");
                }
            }
            catch (Exception ex)
            {
                await Logger.LogAsync(ex);
                await FollowupAsync(
                        "Beim der Löschungung ist ein unbekannter Fehler aufgetreten.",
                        ephemeral: true);
            }
        }

        [SlashCommand("list", "List registered Minecraft accounts.")]
        public async Task List()
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            var accounts = await _minecraftAccountService.ListMinecraftAccountsAsync();

            if (accounts.Count == 0)
            {
                await FollowupAsync(
                    "There are currently no registered Minecraft accounts.");

                return;
            }

            var message = new StringBuilder();

            message.AppendLine("**Registered Minecraft accounts:**");
            message.AppendLine();

            foreach (var account in accounts)
            {
                message.AppendLine(
                    $"• `{account.Username}` — <@{account.DiscordUserId}>");
            }

            await FollowupAsync(message.ToString());
        }

        [SlashCommand("info", "Show information about a Minecraft account.")]
        public async Task Info(string name)
        {
            if (!IsModerationChannel())
            {
                await RespondAsync(
                    "This command can only be used in the moderation channel.",
                    ephemeral: true);

                return;
            }

            await DeferAsync(ephemeral: true);

            var account = await _minecraftAccountService.GetMinecraftAccountAsync(name);

            if (account == null)
            {
                await FollowupAsync(
                    $"No Minecraft account with the name `{name}` was found.",
                    ephemeral: true);

                return;
            }

            var status = account.RemovedAt == null ? "Active" : "Removed";

            var message = new StringBuilder();

            message.AppendLine($"**Minecraft Account: {account.Username}**");
            message.AppendLine($"UUID: `{account.Uuid}`");
            message.AppendLine($"Owner: <@{account.DiscordUserId}>");
            message.AppendLine($"Status: **{status}**");
            message.AppendLine(
                $"Registered: <t:{new DateTimeOffset(account.RegisteredAt).ToUnixTimeSeconds()}:F>");

            if (account.RemovedAt.HasValue)
            {
                message.AppendLine(
                    $"Removed: <t:{new DateTimeOffset(account.RemovedAt.Value).ToUnixTimeSeconds()}:F>");
            }

            var activeBan = account.Bans
                .FirstOrDefault(x => x.IsActive);

            if (activeBan != null)
            {
                message.AppendLine();
                message.AppendLine("**Active Ban**");
                message.AppendLine($"Reason: {activeBan.Reason}");
                message.AppendLine(
                    $"Banned: <t:{new DateTimeOffset(activeBan.BannedAt).ToUnixTimeSeconds()}:F>");
                message.AppendLine($"Banned by: <@{activeBan.BannedByDiscordUserId}>");
            }

            await FollowupAsync(message.ToString());
        }

        private bool IsModerationChannel()
        {
            return Context.Channel.Id == _configuration.ModerationChannelId;
        }
    }
}
