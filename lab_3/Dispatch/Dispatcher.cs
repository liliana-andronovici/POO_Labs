using CarStationLab.Domain;
using CarStationLab.Logging;
using CarStationLab.Stations;

namespace CarStationLab.Dispatch;

public sealed class Dispatcher(IReadOnlyList<CarStation> stations, int serveEvery, Logger logger)
{
    private int sinceServe;
    public void Dispatch(Car car)
    {
        var assigned = false;
        foreach (var station in stations)
        {
            if (!station.CanServe(car)) continue;
            if (station.Queue.IsFull()) { logger.Warn($"station {station.Name} is full; trying the next one for car {car.Id}"); continue; }
            station.AddCar(car);
            assigned = true;
            break;
        }
        sinceServe++;
        if (sinceServe >= serveEvery) ServeAll();
        if (!assigned) throw new NoStationException($"no station can take car {car.Id} ({car.Type}, dining={car.IsDining}, passengers={car.Passengers})");
    }
    public void ServeAll() { foreach (var station in stations) station.ServeCars(); sinceServe = 0; }
    public void Finish() => ServeAll();
}
