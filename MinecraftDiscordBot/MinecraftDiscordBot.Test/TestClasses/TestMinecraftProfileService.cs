using MinecraftDiscordBot.Services;
using MinecraftDiscordBot.Test.Tests;

namespace MinecraftDiscordBot.Test.TestClasses
{
    internal class TestMinecraftProfileService : IMinecraftProfileService
    {

        readonly Dictionary<Guid, string> uuidToName = [];
        readonly Dictionary<string, Guid> nameToUuid = new(StringComparer.OrdinalIgnoreCase);

        public Task<MinecraftProfile?> GetProfileAsync(Guid uuid, CancellationToken cancellationToken = default)
        {
            if (uuid == Guid.Empty)
            {
                return Task.FromResult<MinecraftProfile?>(null);
            }

            if (!uuidToName.TryGetValue(uuid, out var playerName))
            {
                playerName = GenerateRandomName();
                AddToDictionary(uuid, playerName);
            }

            return Task.FromResult<MinecraftProfile?>(new() { Id = uuid.ToString("N"), Name = playerName });
        }

        public Task<MinecraftProfile?> GetProfileAsync(string playerName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return Task.FromResult<MinecraftProfile?>(null);
            }

            if (!nameToUuid.TryGetValue(playerName, out Guid uuid))
            {
                uuid = Guid.CreateVersion7();

                AddToDictionary(uuid, playerName);
            }

            return Task.FromResult<MinecraftProfile?>(new() { Id = uuid.ToString("N"), Name = playerName });
        }

        private void AddToDictionary(Guid uuid, string playerName)
        {
            uuidToName.Add(uuid, playerName);
            nameToUuid.Add(playerName, uuid);
        }

        private static readonly string[] Adjectives =
        [
            "Silent", "Golden", "Brave", "Mighty", "Clever",
            "Swift", "Happy", "Frosty", "Lucky", "Wild",
            "Noble", "Shadow", "Cosmic", "Gentle", "Bright"
        ];

        private static readonly string[] Animals =
        [
            "Fox", "Falcon", "Otter", "Badger", "Wolf",
            "Eagle", "Tiger", "Panda", "Raven", "Dragon",
            "Rabbit", "Lynx", "Bear", "Dolphin", "Hawk"
        ];

        public string GenerateRandomName()
        {
            string name;

            Random random = new(BaseTest.seed);

            do
            {
                name = $"{Adjectives[random.Next(Adjectives.Length)]}" +
                       $"{Animals[random.Next(Animals.Length)]}";
            }
            while (nameToUuid.ContainsKey(name));

            return name;
        }
    }
}
