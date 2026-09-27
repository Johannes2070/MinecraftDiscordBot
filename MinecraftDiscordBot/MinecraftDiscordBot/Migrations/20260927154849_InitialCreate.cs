using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinecraftDiscordBot.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "discord_users",
                columns: table => new
                {
                    Id = table.Column<ulong>(type: "INTEGER", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LeftAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsActive = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_discord_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Action = table.Column<string>(type: "TEXT", nullable: false),
                    Details = table.Column<string>(type: "TEXT", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_discord_users_DiscordUserId",
                        column: x => x.DiscordUserId,
                        principalTable: "discord_users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "bans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Reason = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    BannedByDiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: true),
                    BannedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PardonedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PardonedByDiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: true),
                    PardonReason = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    DiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bans_discord_users_BannedByDiscordUserId",
                        column: x => x.BannedByDiscordUserId,
                        principalTable: "discord_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bans_discord_users_DiscordUserId",
                        column: x => x.DiscordUserId,
                        principalTable: "discord_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bans_discord_users_PardonedByDiscordUserId",
                        column: x => x.PardonedByDiscordUserId,
                        principalTable: "discord_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "minecraft_accounts",
                columns: table => new
                {
                    Uuid = table.Column<Guid>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    DiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    RegisteredAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_minecraft_accounts", x => x.Uuid);
                    table.ForeignKey(
                        name: "FK_minecraft_accounts_discord_users_DiscordUserId",
                        column: x => x.DiscordUserId,
                        principalTable: "discord_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ban_minecraft_accounts",
                columns: table => new
                {
                    BansId = table.Column<int>(type: "INTEGER", nullable: false),
                    MinecraftAccountsUuid = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ban_minecraft_accounts", x => new { x.BansId, x.MinecraftAccountsUuid });
                    table.ForeignKey(
                        name: "FK_ban_minecraft_accounts_bans_BansId",
                        column: x => x.BansId,
                        principalTable: "bans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ban_minecraft_accounts_minecraft_accounts_MinecraftAccountsUuid",
                        column: x => x.MinecraftAccountsUuid,
                        principalTable: "minecraft_accounts",
                        principalColumn: "Uuid",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_DiscordUserId",
                table: "AuditLogs",
                column: "DiscordUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ban_minecraft_accounts_MinecraftAccountsUuid",
                table: "ban_minecraft_accounts",
                column: "MinecraftAccountsUuid");

            migrationBuilder.CreateIndex(
                name: "IX_bans_BannedByDiscordUserId",
                table: "bans",
                column: "BannedByDiscordUserId");

            migrationBuilder.CreateIndex(
                name: "IX_bans_DiscordUserId",
                table: "bans",
                column: "DiscordUserId");

            migrationBuilder.CreateIndex(
                name: "IX_bans_PardonedByDiscordUserId",
                table: "bans",
                column: "PardonedByDiscordUserId");

            migrationBuilder.CreateIndex(
                name: "IX_minecraft_accounts_DiscordUserId",
                table: "minecraft_accounts",
                column: "DiscordUserId");

            migrationBuilder.CreateIndex(
                name: "IX_minecraft_accounts_Username",
                table: "minecraft_accounts",
                column: "Username");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "ban_minecraft_accounts");

            migrationBuilder.DropTable(
                name: "bans");

            migrationBuilder.DropTable(
                name: "minecraft_accounts");

            migrationBuilder.DropTable(
                name: "discord_users");
        }
    }
}
