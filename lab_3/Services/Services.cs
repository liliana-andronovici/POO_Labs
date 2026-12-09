using CarStationLab.Domain;

namespace CarStationLab.Services;

public interface IRefuelable { bool Accepts(CarType type); void Refuel(Car car); }
public interface IDineable { bool Accepts(Passengers passengers); void ServeDinner(Car car); }

public sealed class ElectricStation : IRefuelable
{
    private readonly Stats stats;
    public ElectricStation(Stats stats) => this.stats = stats;
    public bool Accepts(CarType type) => type == CarType.ELECTRIC;
    public void Refuel(Car car) => stats.AddConsumption(car.Type, car.Consumption);
}
public sealed class GasStation : IRefuelable
{
    private readonly Stats stats;
    public GasStation(Stats stats) => this.stats = stats;
    public bool Accepts(CarType type) => type == CarType.GAS;
    public void Refuel(Car car) => stats.AddConsumption(car.Type, car.Consumption);
}
public sealed class PeopleDinner : IDineable
{
    public bool Accepts(Passengers passengers) => passengers == Passengers.PEOPLE;
    public void ServeDinner(Car car) { }
}
public sealed class RobotDinner : IDineable
{
    public bool Accepts(Passengers passengers) => passengers == Passengers.ROBOTS;
    public void ServeDinner(Car car) { }
}
public sealed class NoDining : IDineable
{
    public bool Accepts(Passengers passengers) => false;
    public void ServeDinner(Car car) => throw new InvalidOperationException("NoDining cannot serve a meal");
}

public sealed class Stats(int seed)
{
    private readonly object gate = new();
    public int SEED { get; } = seed;
    public int TOTAL { get; private set; }
    public int REJECTED { get; private set; }
    public int SERVED { get; private set; }
    public int UNSERVED { get; private set; }
    public int ELECTRIC { get; private set; }
    public int GAS { get; private set; }
    public int PEOPLE { get; private set; }
    public int ROBOTS { get; private set; }
    public int DINING { get; private set; }
    public int NOT_DINING { get; private set; }
    public int DINING_BY_PEOPLE { get; private set; }
    public int DINING_BY_ROBOTS { get; private set; }
    public double CONSUMPTION_ELECTRIC { get; private set; }
    public double CONSUMPTION_GAS { get; private set; }
    public void ReadCar(Car car) { lock (gate) { TOTAL++; if (car.Type == CarType.ELECTRIC) ELECTRIC++; else GAS++; if (car.Passengers == Passengers.PEOPLE) PEOPLE++; else ROBOTS++; if (car.IsDining) { DINING++; if (car.Passengers == Passengers.PEOPLE) DINING_BY_PEOPLE++; else DINING_BY_ROBOTS++; } else NOT_DINING++; } }
    public void Reject() { lock (gate) { TOTAL++; REJECTED++; } }
    public void Serve(Car car) { lock (gate) SERVED++; }
    public void Unserve() { lock (gate) UNSERVED++; }
    public void AddConsumption(CarType type, double amount) { lock (gate) { if (type == CarType.ELECTRIC) CONSUMPTION_ELECTRIC += amount; else CONSUMPTION_GAS += amount; } }
    public object ToJson() => new { SEED, TOTAL, REJECTED, SERVED, UNSERVED, ELECTRIC, GAS, PEOPLE, ROBOTS, DINING, NOT_DINING, DINING_BY = new { PEOPLE = DINING_BY_PEOPLE, ROBOTS = DINING_BY_ROBOTS }, CONSUMPTION = new { ELECTRIC = CONSUMPTION_ELECTRIC, GAS = CONSUMPTION_GAS } };
}
