namespace MinecraftDiscordBot.Models
{
    public class AuditLog
    {
        public long Id { get; set; }


        public required string Action { get; set; }

        public string? Details { get; set; }

        public DateTime Timestamp { get; set; }
        public ulong? DiscordUserId { get; set; }
        public DiscordUser? DiscordUser { get; set; }
    }
}
