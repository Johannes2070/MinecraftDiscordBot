using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MinecraftDiscordBot.Classes
{
    public class UtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public UtcDateTimeConverter()
            : base(
                value => value.HasValue
                    ? value.Value.ToUniversalTime()
                    : null,
                value => value.HasValue
                    ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                    : null)
        {
        }
    }
}
