using CarStationLab.Configuration;
using CarStationLab.Domain;
using CarStationLab.Logging;
using CarStationLab.Queues;
using CarStationLab.Services;

namespace CarStationLab.Stations;

public sealed class StationFactory(Config config, Stats stats, Logger logger)
{
    public IReadOnlyList<CarStation> CreateAll()
    {
        var result = new List<CarStation>();
        foreach (var (key, value) in config.Entries.Where(x => x.Key.StartsWith("station.", StringComparison.OrdinalIgnoreCase)))
        {
            var name = key["station.".Length..];
            try { result.Add(Create(name, value)); }
            catch (ConfigException ex) { logger.Error($"station line {key} is broken: {ex.Message}"); throw; }
        }
        if (result.Count == 0) throw new ConfigException("no station.<name> entries configured");
        return result;
    }

    private CarStation Create(string name, string line)
    {
        var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (fields.Length < 3 || fields.Length > 4) throw new ConfigException("expected <FUEL> <DINING_OR_NONE> <queue_type> [capacity]");
        if (!Enum.TryParse<CarType>(fields[0], true, out var type) || !Enum.IsDefined(type)) throw new ConfigException($"invalid fuel '{fields[0]}'");
        IDineable dinner = fields[1].ToUpperInvariant() switch
        {
            "NONE" => new NoDining(), "PEOPLE" => new PeopleDinner(), "ROBOTS" => new RobotDinner(),
            _ => throw new ConfigException($"invalid restaurant '{fields[1]}'")
        };
        IQueue<Car> queue = fields[2].ToLowerInvariant() switch
        {
            "linked" when fields.Length == 3 => new LinkedQueue<Car>(),
            "priority" when fields.Length == 3 => new PriorityConsumptionQueue<Car>(car => car.Consumption),
            "circular" when fields.Length == 4 && int.TryParse(fields[3], out var capacity) && capacity > 0 => new CircularQueue<Car>(capacity),
            "circular" when fields.Length != 4 => throw new ConfigException("circular queue requires capacity"),
            "circular" => throw new ConfigException("circular queue capacity must be a positive integer"),
            "linked" or "priority" => throw new ConfigException($"queue type {fields[2]} does not accept capacity"),
            _ => throw new ConfigException($"invalid queue type '{fields[2]}'")
        };
        IRefuelable fuel = type == CarType.ELECTRIC ? new ElectricStation(stats) : new GasStation(stats);
        logger.Info($"built station {name}: fuel={type}, restaurant={fields[1]}, queue={fields[2]}");
        return new CarStation(name, queue, fuel, dinner, stats, logger);
    }
}
