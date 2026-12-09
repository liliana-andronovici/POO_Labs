# Lab 3: The Car Station — Report Draft

## Interfaces

`ISink`, `IFormatter`, `ICarReader`, `IQueue<T>`, `IRefuelable`, and `IDineable` keep the logger, reader selection, station queues, and station services replaceable. `Logger` depends only on `IFormatter` and `ISink`; `CarStation` depends on `IQueue<Car>`, `IRefuelable`, `IDineable`, shared `Stats`, and `Logger`. `LoggerFactory` and `StationFactory` contain concrete implementation choices.

The three queue implementations are `CircularQueue<T>` (fixed array), `LinkedQueue<T>` (linked nodes), and `PriorityConsumptionQueue<T>` (stable sorted list). They implement their own storage rather than wrapping a built-in queue. Each queue throws `InvalidOperationException` on empty `Dequeue()` so a programming error cannot silently turn into a default car.

## Null Object

`NoDining` implements `IDineable`, accepts no passenger group, and has no restaurant side effects. `CarStation.CanServe` checks dining acceptance only for dining cars, so non-dining cars can use any matching fuel station without null checks.

## Exceptions

`InvalidCarException` reports malformed individual cars; the reader logs the reason, increments `REJECTED`, and continues to the next record. `QueueFullException` reports direct overflow attempts; the dispatcher checks capacity first and tries later compatible stations. `NoStationException` is raised when no compatible station has space; the CLI logs it and increments `UNSERVED`. `ConfigException` reports invalid logging, station, seed, or interval configuration. Missing config files produce a short `ERROR` and exit code 2 without a stack trace.

## Results

Sample run: `dotnet run --project CarStationLab.csproj -- stations-good.conf`. The input includes six valid cars and two malformed cars. Cars 1–5 and 8 are served in the supplied station arrangement; malformed cars 6 and 7 are rejected. The emitted JSON is the program's actual final stats and includes nested `DINING_BY` and `CONSUMPTION` objects.

| Dataset / reference | SEED | TOTAL | SERVED | REJECTED | UNSERVED | Status |
|---|---:|---:|---:|---:|---:|---|
| `cars.txt` with `stations-good.conf` | 42 | 8 | 6 | 2 | 0 | Included sample; exact output appears at run time |
| Seed fixture | — | — | — | — | — | No separate seed fixture or expected output was supplied |
| Chaos fixture | — | — | — | — | — | No separate chaos fixture or expected output was supplied |
| `stats.json` reference | — | — | — | — | — | No reference file was present; compare by field names and nested shape after obtaining it |

`stations-broken.conf` intentionally omits the capacity from a `circular` station. Running it produces an `ERROR` naming the broken station line and exits cleanly with code 2. The subsequent valid station line is not built because invalid configuration aborts startup.

## Reflection

Factories centralize the concrete choices: `LoggerFactory` maps configured formatters and sinks; `StationFactory` maps fuel, restaurant, and queue declarations; `Program` selects the reader using the input extension. Shared `Stats` lets separate instances of the same station/service type contribute to one result. `JsonFormatter` uses `System.Text.Json` to escape log messages safely. The logger threshold follows the order `TRACE`, `INFO`, `WARN`, `ERROR`, `OFF`.

The optional `AsyncSink` owns a background consumer and drains its blocking collection before `Dispose()` returns. A crash that bypasses process cleanup can lose lines still buffered in memory; normal disposal flushes all accepted lines by writing them to the wrapped sink before exit.

### Comparison notes to complete

Run the provided seed/chaos inputs and compare every output field to the assignment's `stats.json` when those external fixtures are available. The draft values above describe the bundled deterministic sample, not an absent course-provided baseline.
