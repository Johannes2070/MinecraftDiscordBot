using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MinecraftDiscordBot.Classes;

namespace MinecraftDiscordBot.Models.Configuration
{
    public class BanConfiguration : IEntityTypeConfiguration<Ban>
    {
        public void Configure(EntityTypeBuilder<Ban> builder)
        {
            builder.ToTable("bans");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Reason)
                .IsRequired()
                .HasMaxLength(1000);

            builder.Property(x => x.BannedAt)
                .IsRequired()
                .HasConversion<UtcDateTimeConverter>();

            builder.Property(x => x.PardonReason)
                .HasMaxLength(1000);

            builder.HasOne(x => x.DiscordUser)
                .WithMany(x => x.Bans)
                .HasForeignKey(x => x.DiscordUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.BannedByDiscordUser)
                .WithMany()
                .HasForeignKey(x => x.BannedByDiscordUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.PardonedByDiscordUser)
                .WithMany()
                .HasForeignKey(x => x.PardonedByDiscordUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.MinecraftAccounts)
                .WithMany(x => x.Bans)
                .UsingEntity("ban_minecraft_accounts");
        }
    }
}
