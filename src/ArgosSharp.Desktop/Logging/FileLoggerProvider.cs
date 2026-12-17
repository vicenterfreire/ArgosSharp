using System.IO;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Logging;

/// <summary>
/// Minimal file logger that keeps diagnostic output under
/// <c>%LocalAppData%\ArgosSharp\logs</c> without external packages.
/// </summary>
public sealed class FileLoggerProvider(string logsDirectory) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName)
    {
        var fileName = $"argossharp-{DateTime.Now:yyyyMMdd}.log";
        return new FileLogger(Path.Combine(logsDirectory, fileName), categoryName);
    }

    public void Dispose()
    {
    }

    private sealed class FileLogger(string path, string category) : ILogger
    {
        private static readonly object Gate = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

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

            var message = formatter(state, exception);
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{logLevel,-11}] {category}: {message}";

            if (exception is not null)
            {
                line += Environment.NewLine + exception;
            }

            try
            {
                lock (Gate)
                {
                    File.AppendAllText(path, line + Environment.NewLine);
                }
            }
            catch (IOException)
            {
                // Logging must never take down the desktop app.
            }
            catch (UnauthorizedAccessException)
            {
                // Logging must never take down the desktop app.
            }
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        public void Dispose()
        {
        }
    }
}
