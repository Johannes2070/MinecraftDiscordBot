using MinecraftDiscordBot.Models;
using MinecraftDiscordBot.Services;

namespace MinecraftDiscordBot.Test.TestClasses
{
    internal class TestMinecarftService :
    IWhitelistService,
    IBanService,
    IPardonService
    {
        public Queue<TestMinecraftServiceAction> Actions { get; } = [];

        //IWhitelistService

        public Task AddAsync(MinecraftAccount account)
        {
            Actions.Enqueue(new(TestMinecraftServiceActions.AddWhitelist, account));
            return Task.CompletedTask;
        }

        public Task RemoveAsync(MinecraftAccount account)
        {
            Actions.Enqueue(new(TestMinecraftServiceActions.RemoveWhitelist, account));
            return Task.CompletedTask;
        }

        //IBanService

        public Task BanAsync(IEnumerable<MinecraftAccount> accounts, string reason)
        {
            foreach (var account in accounts)
            {
                Actions.Enqueue(new TestMinecraftServiceAction(TestMinecraftServiceActions.Ban, account));

            }
            return Task.CompletedTask;
        }

        //IPardonService

        public Task PardonAsync(IEnumerable<MinecraftAccount> accounts)
        {
            foreach (var account in accounts)
            {
                Actions.Enqueue(new TestMinecraftServiceAction(TestMinecraftServiceActions.Pardon, account));

            }
            return Task.CompletedTask;
        }
    }

    internal enum TestMinecraftServiceActions
    {
        AddWhitelist,
        RemoveWhitelist,
        Ban,
        Pardon
    }

    internal readonly record struct TestMinecraftServiceAction
    {
        public readonly DateTime DateTime { get; } = DateTime.UtcNow;
        public readonly TestMinecraftServiceActions Action { get; }
        public readonly MinecraftAccount Account { get; }

        public TestMinecraftServiceAction(TestMinecraftServiceActions action, MinecraftAccount account)
        {
            Action = action;
            Account = new()
            {
                Username = account.Username,
                Uuid = account.Uuid,
                RemovedAt = account.RemovedAt,
                RegisteredAt = account.RegisteredAt
            };

            if (account.DiscordUserId != null)
                Account.SetDiscordUser(new()
                {
                    Id = account.DiscordUserId.Value
                });
        }
    }
}
