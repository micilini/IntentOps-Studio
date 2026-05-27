using System.IO;
using System.Text;
using IntentOps.Contracts.Abstractions;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.Logging;

internal sealed class IntentOpsFileLoggerProvider : ILoggerProvider
{
    private readonly IAppPathProvider paths;
    private readonly object syncRoot = new();
    private bool disposed;

    public IntentOpsFileLoggerProvider(IAppPathProvider paths)
    {
        this.paths = paths;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new IntentOpsFileLogger(categoryName, this);
    }

    public void Dispose()
    {
        disposed = true;
    }

    private void Write(
        string categoryName,
        LogLevel logLevel,
        EventId eventId,
        string message,
        Exception? exception)
    {
        if (disposed
            || logLevel is LogLevel.None or LogLevel.Trace or LogLevel.Debug
            || !categoryName.StartsWith("IntentOps.", StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            paths.EnsureDirectories();
            string filePath = Path.Combine(paths.LogsDirectory, $"intentops-{DateTimeOffset.Now:yyyy-MM-dd}.log");
            string timestamp = DateTimeOffset.Now.ToString("O");

            StringBuilder builder = new();
            builder.Append(timestamp)
                .Append(" [")
                .Append(logLevel)
                .Append("] ")
                .Append(categoryName);

            if (eventId.Id != 0 || !string.IsNullOrWhiteSpace(eventId.Name))
            {
                builder.Append(" (").Append(eventId.Id);
                if (!string.IsNullOrWhiteSpace(eventId.Name))
                {
                    builder.Append(':').Append(eventId.Name);
                }

                builder.Append(')');
            }

            builder.Append(" - ").AppendLine(message);

            if (exception is not null)
            {
                builder.AppendLine(exception.ToString());
            }

            lock (syncRoot)
            {
                File.AppendAllText(filePath, builder.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
        }
    }

    private sealed class IntentOpsFileLogger : ILogger
    {
        private readonly string categoryName;
        private readonly IntentOpsFileLoggerProvider provider;

        public IntentOpsFileLogger(string categoryName, IntentOpsFileLoggerProvider provider)
        {
            this.categoryName = categoryName;
            this.provider = provider;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel is LogLevel.Information or LogLevel.Warning or LogLevel.Error or LogLevel.Critical;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            provider.Write(categoryName, logLevel, eventId, formatter(state, exception), exception);
        }
    }
}
