using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MinecraftDiscordBot.Classes;

namespace MinecraftDiscordBot.Models.Configuration
{
    public class MinecraftAccountConfiguration
      : IEntityTypeConfiguration<MinecraftAccount>
    {
        public void Configure(EntityTypeBuilder<MinecraftAccount> builder)
        {
            builder.ToTable("minecraft_accounts");

            builder.HasKey(x => x.Uuid);

            builder.Property(x => x.Uuid)
                .IsRequired();

            builder.Property(x => x.Username)
                .IsRequired()
                .HasMaxLength(16);

            builder.HasIndex(x => x.Username);

            builder.Property(x => x.RegisteredAt)
                .IsRequired()
                .HasConversion<UtcDateTimeConverter>();

            builder.Property(x => x.RemovedAt)
                .IsRequired(false)
                .HasConversion<UtcDateTimeConverter>();

            builder.HasOne(x => x.DiscordUser)
                .WithMany(x => x.MinecraftAccounts)
                .HasForeignKey(x => x.DiscordUserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
