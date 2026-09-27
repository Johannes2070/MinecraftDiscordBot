using Microsoft.EntityFrameworkCore;
using MinecraftDiscordBot.Models;

namespace MinecraftDiscordBot.Database
{
    public class BotDbContext(DbContextOptions<BotDbContext> options) : DbContext(options)
    {
        public DbSet<DiscordUser> DiscordUsers => Set<DiscordUser>();

        public DbSet<MinecraftAccount> MinecraftAccounts => Set<MinecraftAccount>();

        public DbSet<Ban> Bans => Set<Ban>();

        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(BotDbContext).Assembly);
        }
    }
}
