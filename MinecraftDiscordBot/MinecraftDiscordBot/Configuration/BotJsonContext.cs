using System.Text.Json.Serialization;

namespace MinecraftDiscordBot.Configuration
{
    [JsonSerializable(typeof(DefaultConfiguration))]
    internal partial class BotJsonContext : JsonSerializerContext
    {
    }
}
