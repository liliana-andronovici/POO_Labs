using System.Text.Json;
using CarStationLab.Configuration;
using CarStationLab.Dispatch;
using CarStationLab.Domain;
using CarStationLab.Logging;
using CarStationLab.Reading;
using CarStationLab.Services;
using CarStationLab.Stations;

namespace CarStationLab;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 1) { Console.Error.WriteLine("ERROR: usage: dotnet run -- <config-file>"); return 2; }
        try
        {
            var config = new Config(args[0]);
            using var logger = new LoggerFactory(config).Create("CarStation");
            var seedText = config.RequiredOrDefault("seed", "0", logger);
            if (!int.TryParse(seedText, out var seed)) throw new ConfigException($"invalid seed '{seedText}'");
            var stats = new Stats(seed);
            var stations = new StationFactory(config, stats, logger).CreateAll();
            var input = config.RequiredOrDefault("input", "cars.txt", logger);
            var extension = Path.GetExtension(input).ToLowerInvariant();
            ICarReader reader = extension switch
            {
                ".json" => new JsonCarReader(),
                ".txt" or ".csv" => new LinesCarReader(),
                _ => throw new ConfigException($"unsupported input format '{extension}'")
            };
            if (!File.Exists(input)) throw new ConfigException($"input file not found: {input}");
            var everyText = config.RequiredOrDefault("serve.every", "5", logger);
            if (!int.TryParse(everyText, out var serveEvery) || serveEvery <= 0) throw new ConfigException("serve.every must be a positive integer");
            var dispatcher = new Dispatcher(stations, serveEvery, logger);
            foreach (var car in reader.Read(input, ex => { stats.Reject(); logger.Error($"invalid car: {ex.Message}"); }))
            {
                stats.ReadCar(car);
                logger.Trace($"read car {car.Id}: {car.Type}, {car.Passengers}, dining={car.IsDining}, consumption={car.Consumption}");
                try { dispatcher.Dispatch(car); }
                catch (NoStationException ex) { logger.Error(ex.Message); stats.Unserve(); }
            }
            dispatcher.Finish();
            var json = JsonSerializer.Serialize(stats.ToJson(), new JsonSerializerOptions { WriteIndented = true });
            logger.Info($"final stats: {json}");
            Console.WriteLine(json);
            return 0;
        }
        catch (FileNotFoundException ex) { Console.Error.WriteLine(ex.Message); return 2; }
        catch (ConfigException ex) { Console.Error.WriteLine($"ERROR: {ex.Message}"); return 2; }
        catch (InvalidCarException ex) { Console.Error.WriteLine($"ERROR: {ex.Message}"); return 2; }
        catch (IOException ex) { Console.Error.WriteLine($"ERROR: {ex.Message}"); return 2; }
    }
}
