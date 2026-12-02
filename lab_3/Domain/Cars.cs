namespace CarStationLab.Domain;

public enum CarType { ELECTRIC, GAS }
public enum Passengers { PEOPLE, ROBOTS }

public sealed record Car(int Id, CarType Type, Passengers Passengers, bool IsDining, double Consumption);

public sealed class InvalidCarException(string message) : Exception(message);
public sealed class NoStationException(string message) : Exception(message);
public sealed class QueueFullException(string message) : Exception(message);
