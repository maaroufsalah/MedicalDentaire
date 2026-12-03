using System.Collections.Concurrent;
using MedicalDentaire.Domain;

namespace MedicalDentaire.Api.Hosting;

/// <summary>
/// Blocks an IP address after too many failed sign-ins (default 5 failures within 15 minutes → 15 minutes blocked).
/// Complements the per-account Identity lockout: together they stop both password spraying across accounts and
/// guessing on one account. In memory: one API instance per environment, a restart clears the counters.
/// </summary>
public sealed class LoginThrottle(IConfiguration configuration, TimeProvider clock)
{
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private int MaxFailures => configuration.GetValue("Auth:LoginFailuresPerIp", 5);
    private TimeSpan Window => TimeSpan.FromMinutes(configuration.GetValue("Auth:LoginBlockMinutes", 15));

    public void ThrowIfBlocked(string? ip)
    {
        if (ip is null || !_entries.TryGetValue(ip, out var entry)) return;
        lock (entry)
        {
            if (entry.BlockedUntil is { } until && until > clock.GetUtcNow())
            {
                throw new DomainException("TOO_MANY_ATTEMPTS", "Too many failed sign-in attempts from this address. Try again later.");
            }
        }
    }

    public void RecordFailure(string? ip)
    {
        // Requests without a client address (in-process test server) are not throttled.
        if (ip is null) return;
        var now = clock.GetUtcNow();
        var entry = _entries.GetOrAdd(ip, _ => new Entry());
        lock (entry)
        {
            if (now - entry.WindowStart > Window) { entry.WindowStart = now; entry.Failures = 0; entry.BlockedUntil = null; }
            entry.Failures++;
            if (entry.Failures >= MaxFailures) entry.BlockedUntil = now + Window;
        }

        // Bounded memory: forget addresses idle for longer than the window.
        if (_entries.Count > 10_000)
        {
            foreach (var (key, value) in _entries)
            {
                if (now - value.WindowStart > Window && (value.BlockedUntil is null || value.BlockedUntil < now)) _entries.TryRemove(key, out _);
            }
        }
    }

    public void Reset(string? ip)
    {
        if (ip is not null) _entries.TryRemove(ip, out _);
    }

    private sealed class Entry
    {
        public DateTimeOffset WindowStart { get; set; } = DateTimeOffset.MinValue;
        public int Failures { get; set; }
        public DateTimeOffset? BlockedUntil { get; set; }
    }
}
