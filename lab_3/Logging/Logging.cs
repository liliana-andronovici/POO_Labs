using System.Text.Json;

namespace CarStationLab.Logging;

public enum LogLevel { TRACE = 0, INFO = 1, WARN = 2, ERROR = 3, OFF = 4 }

public interface ISink { void Write(string line); }
public interface IFormatter { string Format(LogLevel level, string loggerName, string message); }

public sealed class ConsoleSink : ISink
{
    public void Write(string line) => Console.WriteLine(line);
}

public sealed class FileSink(string path) : ISink
{
    private readonly object gate = new();
    public void Write(string line) { lock (gate) File.AppendAllText(path, line + Environment.NewLine); }
}

public sealed class MultiSink(IEnumerable<ISink> sinks) : ISink, IDisposable
{
    private readonly ISink[] sinks = sinks.ToArray();
    public void Write(string line) { foreach (var sink in sinks) sink.Write(line); }
    public void Dispose() { foreach (var sink in sinks) if (sink is IDisposable disposable) disposable.Dispose(); }
}

public sealed class NullSink : ISink { public void Write(string line) { } }

public sealed class AsyncSink : ISink, IDisposable
{
    private readonly ISink inner;
    private readonly System.Collections.Concurrent.BlockingCollection<string> lines = new();
    private readonly Thread worker;
    private bool disposed;
    public AsyncSink(ISink inner)
    {
        this.inner = inner;
        worker = new Thread(() => { foreach (var line in lines.GetConsumingEnumerable()) inner.Write(line); }) { IsBackground = true, Name = "log-sink" };
        worker.Start();
    }
    public void Write(string line)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        lines.Add(line);
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        lines.CompleteAdding();
        worker.Join(); // consuming enumerable drains all queued lines before exit
        lines.Dispose();
    }
}

public sealed class PatternFormatter(string pattern = "%t [%l] %n: %m") : IFormatter
{
    public string Format(LogLevel level, string loggerName, string message)
    {
        var values = new Dictionary<char, string> { ['t'] = DateTimeOffset.Now.ToString("O"), ['l'] = level.ToString(), ['n'] = loggerName, ['m'] = message };
        var result = new System.Text.StringBuilder();
        for (var i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == '%' && i + 1 < pattern.Length)
            {
                var token = pattern[++i];
                if (token == '%') result.Append('%');
                else if (values.TryGetValue(token, out var value)) result.Append(value);
                else result.Append('%').Append(token);
            }
            else result.Append(pattern[i]);
        }
        return result.ToString();
    }
}

public sealed class JsonFormatter : IFormatter
{
    public string Format(LogLevel level, string loggerName, string message) => JsonSerializer.Serialize(new
    {
        time = DateTimeOffset.Now,
        level = level.ToString(),
        logger = loggerName,
        message
    });
}

public sealed class Logger(string name, LogLevel level, IFormatter formatter, ISink sink) : IDisposable
{
    public void Trace(string message) => Log(LogLevel.TRACE, message);
    public void Info(string message) => Log(LogLevel.INFO, message);
    public void Warn(string message) => Log(LogLevel.WARN, message);
    public void Error(string message) => Log(LogLevel.ERROR, message);
    public void Log(LogLevel entryLevel, string message)
    {
        if (level == LogLevel.OFF || entryLevel < level) return;
        sink.Write(formatter.Format(entryLevel, name, message));
    }
    public void Dispose() { if (sink is IDisposable disposable) disposable.Dispose(); }
}
