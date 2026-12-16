# Minecraft Discord Bot

A Discord bot for managing Minecraft account registrations and linking Minecraft accounts with Discord users.

## Features

- **Minecraft Account Management** – Manage Minecraft accounts and their association with Discord users.
- **Discord Integration** – Interact with the bot through Discord slash commands.
- **Account Synchronization** – Synchronize Minecraft accounts and Discord users.
- **Moderation** – Includes moderation functionality, such as banning Discord users.
- **Persistent Storage** – Automatically initializes and manages the application's database.

## Technologies

- C#
- .NET 10
- [Discord.NET](https://github.com/discord-net/Discord.Net)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)

## Requirements

- .NET 10 Runtime (for standalone deployments)
- A Discord Bot Application
- A Discord server where the bot can be invited

## Getting Started

### Docker (Recommended)

The easiest way to run the bot is using the prebuilt Docker image.

**Docker Hub:** [johannes2070/minecraftdiscordbot](https://hub.docker.com/r/johannes2070/minecraftdiscordbot)

Pull the latest image:

```bash
docker pull johannes2070/minecraftdiscordbot:latest
```

Run the container:

```bash
docker run -d \
  --name minecraft-discord-bot \
  --restart unless-stopped \
  -e APP_DATA_DIR=/data \
  -v ./data:/data \
  johannes2070/minecraftdiscordbot:latest
```

### Persistent Storage

The application uses the `APP_DATA_DIR` environment variable to determine where application data is stored.

This allows you to keep persistent data outside the container's filesystem.

For Docker deployments, mount a volume to the configured directory to ensure that application data survives container updates and recreation.

| Environment Variable | Description |
|---|---|
| `APP_DATA_DIR` | Directory used to store persistent application data. |

If `APP_DATA_DIR` is configured, make sure the directory exists and is writable by the application.

## Running Without Docker

### 1. Clone the repository

```bash
git clone https://github.com/Johannes2070/MinecraftDiscordBot.git
cd MinecraftDiscordBot
```

### 2. Build the application

```bash
dotnet restore
dotnet publish -c Release
```

### 3. Start the application

Run the published executable for your target platform.

Make sure the application has access to its required environment variables and persistent storage directory.

## Pterodactyl

The Docker image can also be used with [Pterodactyl](https://pterodactyl.io/).

Recommended configuration:

- **Docker Image:** `johannes2070/minecraftdiscordbot:latest`
- **Persistent Storage:** Mount the server's data directory.
- **Environment Variable:** Set `APP_DATA_DIR` to the mounted storage path (/home/container).
- **Restart Policy:** Use the panel's automatic restart functionality.

Ensure that the configured data directory is writable by the container.

## License

This project is licensed under the GNU General Public License v3.0.
See the [LICENSE](LICENSE) file for details.
