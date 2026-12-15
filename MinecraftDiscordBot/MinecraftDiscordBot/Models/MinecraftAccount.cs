namespace MinecraftDiscordBot.Models
{
    public record class MinecraftAccount
    {
        public required Guid Uuid { get; set; }
        public required string Username { get; set; }
        public ulong? DiscordUserId { get; private set; }
        public DiscordUser? DiscordUser { get; private set; }
        /// <summary>
        /// RegisteredAt in UTC
        /// </summary>
        public DateTime RegisteredAt { get; set; }
        public DateTime? RemovedAt { get; set; }


        public ICollection<Ban> Bans { get; set; } = [];

        public void SetDiscordUser(DiscordUser? user)
        {
            DiscordUser = user;
            DiscordUserId = user?.Id;
        }
    }
}
