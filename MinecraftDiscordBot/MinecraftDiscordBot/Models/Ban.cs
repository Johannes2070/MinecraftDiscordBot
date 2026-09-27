namespace MinecraftDiscordBot.Models
{
    public class Ban
    {
        public int Id { get; set; }

        public required string Reason { get; set; }
        public ulong? BannedByDiscordUserId { get; set; }
        public DiscordUser? BannedByDiscordUser { get; set; }
        public DateTime BannedAt { get; set; }

        public DateTime? PardonedAt { get; set; }
        public ulong? PardonedByDiscordUserId { get; set; }
        public DiscordUser? PardonedByDiscordUser { get; set; }
        public string? PardonReason { get; set; }

        public bool IsActive { get; set; } = true;

        public ulong? DiscordUserId { get; set; }
        public DiscordUser? DiscordUser { get; set; }

        public ICollection<MinecraftAccount> MinecraftAccounts { get; set; } = [];
    }
}
