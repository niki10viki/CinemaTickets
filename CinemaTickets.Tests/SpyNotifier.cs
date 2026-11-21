using CinemaTickets.Core.Abstractions;

namespace CinemaTickets.Tests;

// шпигун: запам'ятовує сповіщення, щоб тест перевірив сам факт виклику
internal sealed class SpyNotifier : INotifier
{
    public List<int> NotifiedViewers { get; } = new();

    public void Notify(int viewerId, string message) => NotifiedViewers.Add(viewerId);
}
