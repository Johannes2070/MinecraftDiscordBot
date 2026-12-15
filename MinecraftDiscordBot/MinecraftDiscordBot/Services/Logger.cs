using Discord;

namespace MinecraftDiscordBot.Services
{
    public static class Logger
    {
        public static Task LogAsync(LogMessage message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");

            return LogAsync($"[{timestamp}] " +
            $"[{message.Severity}] " +
            $"{message.Source}: " +
            $"{message.Message}"+ 
            (message.Exception!= null? "/n"+message.Exception:""));
        }

        public static Task LogAsync(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");

            Console.WriteLine($"[{timestamp}]: {message}");

            return Task.CompletedTask;
        }

        public static Task LogAsync(Exception ex)
        {
            return LogAsync(ex.ToString());
        }
        
    }
}
