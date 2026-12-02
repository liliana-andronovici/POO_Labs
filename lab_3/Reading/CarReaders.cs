using System.Text.Json;
using CarStationLab.Domain;

namespace CarStationLab.Reading;

public interface ICarReader { IEnumerable<Car> Read(string path, Action<InvalidCarException> onInvalid); }

public sealed class LinesCarReader : ICarReader
{
    public IEnumerable<Car> Read(string path, Action<InvalidCarException> onInvalid)
    {
        var lineNo = 0;
        foreach (var line in File.ReadLines(path))
        {
            lineNo++;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#')) continue;
            var fields = line.Split(',', StringSplitOptions.TrimEntries);
            Car? car = null;
            try { car = Parse(fields, lineNo); }
            catch (InvalidCarException ex) { onInvalid(ex); }
            if (car is not null) yield return car;
        }
    }
    private static Car Parse(string[] f, int n)
    {
        if (f.Length < 5) throw new InvalidCarException($"line {n}: missing fields (expected id,type,passengers,dining,consumption)");
        if (!int.TryParse(f[0], out var id)) throw new InvalidCarException($"line {n}: invalid car id '{f[0]}'");
        if (!Enum.TryParse<CarType>(f[1], true, out var type) || !Enum.IsDefined(type)) throw new InvalidCarException($"car {id}: unknown type {f[1]}");
        if (!Enum.TryParse<Passengers>(f[2], true, out var passengers) || !Enum.IsDefined(passengers)) throw new InvalidCarException($"car {id}: invalid passengers '{f[2]}'");
        if (!bool.TryParse(f[3], out var dining)) throw new InvalidCarException($"car {id}: invalid dining value '{f[3]}'");
        if (!double.TryParse(f[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var consumption)) throw new InvalidCarException($"car {id}: non-numeric consumption '{f[4]}'");
        if (consumption < 0) throw new InvalidCarException($"car {id}: negative consumption {consumption}");
        return new Car(id, type, passengers, dining, consumption);
    }
}

public sealed class JsonCarReader : ICarReader
{
    public IEnumerable<Car> Read(string path, Action<InvalidCarException> onInvalid)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(File.ReadAllText(path)); }
        catch (JsonException ex) { throw new InvalidCarException($"invalid JSON input: {ex.Message}"); }
        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new InvalidCarException("JSON cars input must be an array");
            var index = 0;
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                index++;
                Car? car = null;
                try { car = Parse(item, index); }
                catch (InvalidCarException ex) { onInvalid(ex); }
                if (car is not null) yield return car;
            }
        }
    }
    private static Car Parse(JsonElement e, int index)
    {
        if (e.ValueKind != JsonValueKind.Object) throw new InvalidCarException($"car at index {index}: expected object");
        var id = ReadInt(e, "id", index);
        var typeText = ReadString(e, "type", id);
        if (!Enum.TryParse<CarType>(typeText, true, out var type) || !Enum.IsDefined(type)) throw new InvalidCarException($"car {id}: unknown type {typeText}");
        var pText = ReadString(e, "passengers", id);
        if (!Enum.TryParse<Passengers>(pText, true, out var passengers) || !Enum.IsDefined(passengers)) throw new InvalidCarException($"car {id}: invalid passengers '{pText}'");
        if (!e.TryGetProperty("isDining", out var diningProp) || (diningProp.ValueKind != JsonValueKind.True && diningProp.ValueKind != JsonValueKind.False)) throw new InvalidCarException($"car {id}: missing or invalid isDining");
        if (!e.TryGetProperty("consumption", out var consumptionProp) || !consumptionProp.TryGetDouble(out var consumption)) throw new InvalidCarException($"car {id}: missing or non-numeric consumption");
        if (consumption < 0) throw new InvalidCarException($"car {id}: negative consumption {consumption}");
        return new Car(id, type, passengers, diningProp.GetBoolean(), consumption);
    }
    private static int ReadInt(JsonElement e, string key, int i) => e.TryGetProperty(key, out var p) && p.TryGetInt32(out var n) ? n : throw new InvalidCarException($"car at index {i}: missing or invalid {key}");
    private static string ReadString(JsonElement e, string key, int id) => e.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String && p.GetString() is { } s ? s : throw new InvalidCarException($"car {id}: missing or null {key}");
}
