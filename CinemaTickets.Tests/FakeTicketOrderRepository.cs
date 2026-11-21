using CinemaTickets.Core.Abstractions;
using CinemaTickets.Core.Domain;

namespace CinemaTickets.Tests;

// фейк: спрощене, але робоче сховище в пам'яті; читає те, що в нього записали
internal sealed class FakeTicketOrderRepository : ITicketOrderRepository
{
    private readonly Dictionary<int, TicketOrder> _items = new();

    public int AddCalls { get; private set; }

    public void Add(TicketOrder order)
    {
        _items[order.Id] = order;
        AddCalls++;
    }

    public TicketOrder? FindById(int id) =>
        _items.TryGetValue(id, out TicketOrder? found)
            ? found
            : null;

    public IReadOnlyList<TicketOrder> GetAll() => _items.Values.ToList();
}
