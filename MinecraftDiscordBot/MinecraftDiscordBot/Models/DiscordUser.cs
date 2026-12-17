namespace MinecraftDiscordBot.Models
{
    public class DiscordUser
    {
        public ulong Id { get; set; }
        public DateTime JoinedAt { get; set; }

        public DateTime? LeftAt { get; set; }

        public DiscordUserStatus IsActive { get; set; }

        public ICollection<MinecraftAccount> MinecraftAccounts { get; set; } = [];

        public ICollection<Ban> Bans { get; set; } = [];

        public ICollection<AuditLog> AuditLogs { get; set; } = [];
    }

    public enum DiscordUserStatus
    {
        Active,
        Inactive
    }
}
