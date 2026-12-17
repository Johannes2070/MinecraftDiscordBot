namespace MinecraftDiscordBot.Test.Extentions
{
    internal static class RandomExtention
    {
        internal static ulong NextUInt64(this Random random)
        {
            byte[] bytes = new byte[8];
            random.NextBytes(bytes);

            return BitConverter.ToUInt64(bytes);
        }
    }
}
