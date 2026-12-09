# Lab 3: The Car Station

## Build and run

From this directory:

```powershell
dotnet build CarStationLab.csproj
dotnet run --project CarStationLab.csproj -- stations-good.conf
```

Use `stations-broken.conf` to see startup validation for an invalid circular queue declaration. Input paths are resolved from the current working directory. To use JSON input, set `input = cars.json`; both readers are selected from the configured file extension.

The sample run prints structured logs followed by final JSON statistics. The good sample has six valid cars and two rejected cars. Empty queue `Dequeue()` calls throw `InvalidOperationException`; this makes misuse visible instead of returning an ambiguous default value.

## Configuration

Each station is declared as `station.<name> = <FUEL> <DINING_OR_NONE> <queue_type> [capacity]`. Queue types are `circular`, `linked`, and `priority`; circular queues require a positive capacity. `log.sinks` accepts comma-separated `console`, `file`, `async-console`, and `none` entries.
