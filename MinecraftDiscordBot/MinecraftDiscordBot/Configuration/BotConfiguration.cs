using System.ComponentModel.DataAnnotations;

namespace MinecraftDiscordBot.Configuration
{
    public class BotConfiguration
    {
        [Required(ErrorMessage = "Discord bot token was not configured.")]
        public string? Token { get; set; }


        [Required(ErrorMessage = "Discord user channel ID was not configured.")]
        public ulong? UserChannelId { get; set; }

        [Required(ErrorMessage = "Discord moderation channel ID was not configured.")]
        public ulong? ModerationChannelId { get; set; }

        [Required(ErrorMessage = "Discord action channel ID was not configured.")]
        public ulong? ActionChannelId { get; set; }
    }
}
