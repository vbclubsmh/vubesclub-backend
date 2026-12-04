using Microsoft.EntityFrameworkCore;
using VubesClub.Api.Infrastructure;

namespace VubesClub.Api.Modules.Identity;

/// <summary>
/// Üyenin giriş adımlarını kaydeder. Takip yardımcı bir bilgidir: kayıt başarısız olursa istek etkilenmez.
/// Açık bir veritabanı işleminin içinden çağrılmamalıdır.
/// </summary>
public sealed class JourneyLog(ClubDb db, TimeProvider clock, ILogger<JourneyLog> logger)
{
    public Task CodeRequested(Guid memberId, CancellationToken ct) => Write(now => $"""
        INSERT INTO member_journey (id, code_requested_at) VALUES ({memberId}, {now})
        ON CONFLICT (id) DO UPDATE SET code_requested_at = excluded.code_requested_at
        """, ct);

    public Task SignedIn(Guid memberId, CancellationToken ct) => Write(now => $"""
        INSERT INTO member_journey (id, signed_in_at, seen_at) VALUES ({memberId}, {now}, {now})
        ON CONFLICT (id) DO UPDATE SET signed_in_at = excluded.signed_in_at, seen_at = excluded.seen_at
        """, ct);

    // Her istekte yazılmaz: dakikada bir ya da onaydan sonraki ilk istekte güncellenir.
    public Task Seen(Guid memberId, CancellationToken ct) => Write(now => $"""
        INSERT INTO member_journey (id, seen_at) VALUES ({memberId}, {now})
        ON CONFLICT (id) DO UPDATE SET seen_at = excluded.seen_at
        WHERE member_journey.seen_at IS NULL OR member_journey.seen_at < {now.AddMinutes(-1)}
           OR member_journey.seen_at < member_journey.approved_at
        """, ct);

    public Task EventsSeen(Guid memberId, CancellationToken ct) => Write(now => $"""
        INSERT INTO member_journey (id, events_seen_at) VALUES ({memberId}, {now})
        ON CONFLICT (id) DO UPDATE SET events_seen_at = excluded.events_seen_at
        WHERE member_journey.events_seen_at IS NULL
        """, ct);

    private async Task Write(Func<DateTime, FormattableString> statement, CancellationToken ct)
    {
        try { await db.Database.ExecuteSqlInterpolatedAsync(statement(clock.GetUtcNow().UtcDateTime), ct); }
        catch (Exception failure) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Üye adımı kaydedilemedi ({Type})", failure.GetType().Name);
        }
    }
}
