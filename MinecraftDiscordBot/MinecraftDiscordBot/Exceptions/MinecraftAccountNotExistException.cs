namespace MinecraftDiscordBot.Exceptions
{
    public class MinecraftPlayerNotFoundException : Exception
    {
        public string? PlayerName { get; }
        public Guid? Uuid { get; }

        public MinecraftPlayerNotFoundException(string playerName)
            : base($"Minecraft player `{playerName}` does not exist.")
        {
            PlayerName = playerName;
        }

        public MinecraftPlayerNotFoundException(Guid uuid)
            : base($"Minecraft player with UUID `{uuid}` does not exist.")
        {
            Uuid = uuid;
        }
    }
}
    