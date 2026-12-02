using CarStationLab.Domain;
using CarStationLab.Logging;
using CarStationLab.Queues;
using CarStationLab.Services;

namespace CarStationLab.Stations;

public sealed class CarStation(string name, IQueue<Car> queue, IRefuelable fuel, IDineable dining, Stats stats, Logger logger)
{
    public string Name { get; } = name;
    public IQueue<Car> Queue { get; } = queue;
    public bool CanServe(Car car) => fuel.Accepts(car.Type) && (!car.IsDining || dining.Accepts(car.Passengers));
    public void AddCar(Car car)
    {
        Queue.Enqueue(car);
        logger.Trace($"car {car.Id} added to station {Name}");
    }
    public int ServeCars()
    {
        var served = 0;
        while (!Queue.IsEmpty())
        {
            var car = Queue.Dequeue();
            if (car.IsDining) dining.ServeDinner(car);
            fuel.Refuel(car);
            stats.Serve(car);
            served++;
        }
        logger.Info($"station {Name} served {served} cars");
        return served;
    }
}
