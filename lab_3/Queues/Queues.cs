using CarStationLab.Domain;

namespace CarStationLab.Queues;

public interface IQueue<T>
{
    void Enqueue(T item);
    T Dequeue();
    int Size();
    bool IsEmpty();
    bool IsFull() => false;
}

// Empty dequeue throws InvalidOperationException, matching standard collection expectations.
public sealed class CircularQueue<T>(int capacity) : IQueue<T>
{
    private readonly T?[] items = capacity > 0 ? new T[capacity] : throw new ArgumentOutOfRangeException(nameof(capacity));
    private int head, count;
    public void Enqueue(T item)
    {
        if (IsFull()) throw new QueueFullException($"circular queue capacity {capacity} reached");
        items[(head + count) % capacity] = item;
        count++;
    }
    public T Dequeue()
    {
        if (IsEmpty()) throw new InvalidOperationException("cannot dequeue from an empty queue");
        var item = items[head]!;
        items[head] = default;
        head = (head + 1) % capacity;
        count--;
        return item;
    }
    public int Size() => count;
    public bool IsEmpty() => count == 0;
    public bool IsFull() => count == capacity;
}

public sealed class LinkedQueue<T> : IQueue<T>
{
    private sealed class Node(T value) { public T Value = value; public Node? Next; }
    private Node? head, tail;
    private int count;
    public void Enqueue(T item) { var node = new Node(item); if (tail is null) head = tail = node; else { tail.Next = node; tail = node; } count++; }
    public T Dequeue()
    {
        if (head is null) throw new InvalidOperationException("cannot dequeue from an empty queue");
        var item = head.Value; head = head.Next; if (head is null) tail = null; count--; return item;
    }
    public int Size() => count;
    public bool IsEmpty() => count == 0;
}

// Stable ascending priority queue. Equal priorities retain insertion order.
public sealed class PriorityConsumptionQueue<T>(Func<T, double> priority) : IQueue<T>
{
    private readonly List<(T Item, long Sequence)> items = [];
    private long sequence;
    public void Enqueue(T item)
    {
        var entry = (item, sequence++);
        var index = items.FindIndex(x => priority(x.Item) > priority(item));
        if (index < 0) items.Add(entry); else items.Insert(index, entry);
    }
    public T Dequeue() { if (IsEmpty()) throw new InvalidOperationException("cannot dequeue from an empty queue"); var item = items[0].Item; items.RemoveAt(0); return item; }
    public int Size() => items.Count;
    public bool IsEmpty() => items.Count == 0;
}
