using Microsoft.EntityFrameworkCore;
using VubesClub.Api.Infrastructure;
using VubesClub.Api.Persistence;

namespace VubesClub.Api.Modules.Identity;

/// <summary>Üyenin kendi hesabını kalıcı olarak silmesi (başvuru, katılım, oturum ve fotoğraflar dahil).</summary>
public sealed class AccountService(ClubDb db, AvatarStore avatars)
{
    public async Task Delete(Guid memberId, CancellationToken ct)
    {
        var phone = await db.Set<Member>().Where(m => m.Id == memberId).Select(m => m.Phone).SingleOrDefaultAsync(ct)
            ?? throw ApiFault.Missing();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Giriş doğrulaması ve Studio kararları aynı GSM kilidini alır.
        await db.LockAsync("otp:" + phone, ct);
        await db.LockAsync("avatar:" + memberId, ct);

        if (await db.Set<Trainer>().AnyAsync(t => t.MemberId == memberId, ct))
            throw ApiFault.Conflict("TRAINER_ACCOUNT", "Eğitmen hesabını kapatmak için support@vubesclub.com adresine yazın.");
        // Gerçek tahsilat kayıtlarının saklama yükümlülüğü ayrıca ele alınmalıdır.
        var charged = await (from p in db.Set<PaymentRow>()
                             join h in db.Set<HoldRow>() on p.HoldId equals h.Id
                             where h.MemberId == memberId && p.Amount > 0 && p.Provider != "placeholder" &&
                                   p.Provider != "development" && p.Provider != "development-seed"
                             select p.Id).AnyAsync(ct);
        if (charged)
            throw ApiFault.Conflict("PAYMENT_HISTORY", "Ödeme kaydınız var. Hesabınızı kapatmak için support@vubesclub.com adresine yazın.");

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM rating_row WHERE member_id = {memberId};
            DELETE FROM request_key WHERE member_id = {memberId};
            DELETE FROM pass_row WHERE booking_id IN (SELECT id FROM booking_row WHERE member_id = {memberId});
            DELETE FROM booking_row WHERE member_id = {memberId};
            DELETE FROM refund_row WHERE payment_id IN
                (SELECT p.id FROM payment_row p JOIN hold_row h ON h.id = p.hold_id WHERE h.member_id = {memberId});
            DELETE FROM payment_notice WHERE payment_id IN
                (SELECT p.id FROM payment_row p JOIN hold_row h ON h.id = p.hold_id WHERE h.member_id = {memberId});
            DELETE FROM payment_row WHERE hold_id IN (SELECT id FROM hold_row WHERE member_id = {memberId});
            DELETE FROM hold_row WHERE member_id = {memberId};
            DELETE FROM last_location WHERE share_id IN (SELECT id FROM location_share WHERE member_id = {memberId});
            DELETE FROM location_share WHERE member_id = {memberId};
            DELETE FROM assignment WHERE member_id = {memberId};
            DELETE FROM saved_event WHERE member_id = {memberId};
            DELETE FROM otp_challenge WHERE phone = {phone};
            DELETE FROM contact_change WHERE member_id = {memberId};
            UPDATE invitation SET expires = least(expires, now()), used_by = NULL WHERE used_by = {memberId};
            DELETE FROM application_entry WHERE member_id = {memberId};
            DELETE FROM mobile_session WHERE member_id = {memberId};
            DELETE FROM subscription WHERE member_id = {memberId};
            DELETE FROM crew_mate WHERE member_id = {memberId};
            DELETE FROM follow WHERE member_id = {memberId};
            DELETE FROM introduction_row WHERE member_id = {memberId};
            DELETE FROM trainer_link WHERE member_id = {memberId};
            DELETE FROM member WHERE id = {memberId};
            """, ct);
        await transaction.CommitAsync(ct);
        avatars.RemoveOthers(memberId, null);
    }
}
