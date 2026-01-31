using System.Collections.Concurrent;
using System.Threading;

namespace UserManagementAPI;
public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _store = new();
    private int _nextId = 0; // Interlocked will increment to 1 first

    public (IEnumerable<User> Items, int TotalCount) GetPage(int page, int pageSize, string? q)
    {
        // Efficient enumeration: avoid materializing large lists
        var skip = Math.Max(0, (page - 1) * pageSize);
        IEnumerable<User> query = _store.Values;

        if (!string.IsNullOrWhiteSpace(q))
        {
            var qLower = q.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FirstName.ToLowerInvariant().Contains(qLower) ||
                u.LastName.ToLowerInvariant().Contains(qLower) ||
                u.Email.ToLowerInvariant().Contains(qLower));
        }

        var total = query.Count();
        var pageItems = query
            .OrderBy(u => u.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToList(); // materialize only the page

        return (pageItems, total);
    }

    public IEnumerable<User> GetAll() => _store.Values.OrderBy(u => u.Id);

    public User? Get(int id) => _store.TryGetValue(id, out var u) ? u : null;

    public User Add(User user)
    {
        var id = Interlocked.Increment(ref _nextId);
        user.Id = id;
        _store[id] = user;
        return user;
    }

    public bool Update(int id, User user)
    {
        if (!_store.ContainsKey(id)) return false;
        user.Id = id;
        _store[id] = user;
        return true;
    }

    public bool Delete(int id) => _store.TryRemove(id, out _);
}