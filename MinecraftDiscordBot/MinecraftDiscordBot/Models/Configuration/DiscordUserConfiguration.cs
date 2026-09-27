using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MinecraftDiscordBot.Classes;

namespace MinecraftDiscordBot.Models.Configuration
{
    public class DiscordUserConfiguration : IEntityTypeConfiguration<DiscordUser>
    {
        public void Configure(EntityTypeBuilder<DiscordUser> builder)
        {
            builder.ToTable("discord_users");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .ValueGeneratedNever();

            builder.Property(x => x.JoinedAt)
                .IsRequired()
                .HasConversion<UtcDateTimeConverter>();

            builder.Property(x => x.LeftAt)
                .IsRequired(false)
                .HasConversion<UtcDateTimeConverter>();

            builder.Property(x => x.IsActive)
                .IsRequired();

            builder.HasMany(x => x.MinecraftAccounts)
                .WithOne(x => x.DiscordUser)
                .HasForeignKey(x => x.DiscordUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
