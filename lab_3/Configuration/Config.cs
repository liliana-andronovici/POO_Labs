using CarStationLab.Logging;

namespace CarStationLab.Configuration;

public sealed class ConfigException(string message) : Exception(message);

public sealed class Config
{
    private readonly Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);
    public Config(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"ERROR: configuration file not found: {path}");
        var lineNo = 0;
        foreach (var raw in File.ReadLines(path))
        {
            lineNo++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var split = line.IndexOf('=');
            if (split <= 0) throw new ConfigException($"line {lineNo}: expected key = value");
            values[line[..split].Trim()] = line[(split + 1)..].Trim();
        }
    }
    public string? Get(string key) => values.GetValueOrDefault(key);
    public string GetOr(string key, string defaultValue) => Get(key) ?? defaultValue;
    public string? this[string key] => Get(key);
    public IEnumerable<KeyValuePair<string, string>> Entries => values;

    public string RequiredOrDefault(string key, string fallback, Logger logger)
    {
        var value = Get(key);
        if (value is not null) return value;
        logger.Warn($"missing {key}; using default '{fallback}'");
        return fallback;
    }
}

public sealed class LoggerFactory(Config config)
{
    public Logger Create(string name)
    {
        var levelText = config.Get("log.level");
        if (levelText is null) Console.Error.WriteLine("WARN: missing log.level; using default INFO");
        if (!Enum.TryParse<LogLevel>(levelText ?? "INFO", true, out var level)) throw new ConfigException($"invalid log.level '{levelText}'");

        var formatterName = config.Get("log.format");
        if (formatterName is null) Console.Error.WriteLine("WARN: missing log.format; using default pattern");
        formatterName ??= "pattern";
        if (formatterName.Equals("pattern", StringComparison.OrdinalIgnoreCase) && config.Get("log.pattern") is null)
            Console.Error.WriteLine("WARN: missing log.pattern; using default pattern");
        IFormatter formatter = formatterName.ToLowerInvariant() switch
        {
            "pattern" => new PatternFormatter(config.GetOr("log.pattern", "%t [%l] %n: %m")),
            "json" => new JsonFormatter(),
            _ => throw new ConfigException($"invalid log.format '{formatterName}'")
        };
        var sinksText = config.Get("log.sinks");
        if (sinksText is null) Console.Error.WriteLine("WARN: missing log.sinks; using default console");
        var names = (sinksText ?? "console").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (names.Length == 0) throw new ConfigException("invalid log.sinks: at least one sink is required");
        var sinks = new List<ISink>();
        foreach (var sinkName in names)
            sinks.Add(sinkName.ToLowerInvariant() switch
            {
                "console" => new ConsoleSink(),
                "none" => new NullSink(),
                "async-console" => new AsyncSink(new ConsoleSink()),
                "file" => new FileSink(config.GetOr("log.file", "station.log")),
                _ => throw new ConfigException($"invalid log.sinks entry '{sinkName}'")
            });
        ISink sink = sinks.Count == 1 ? sinks[0] : new MultiSink(sinks);
        return new Logger(name, level, formatter, sink);
    }
}
