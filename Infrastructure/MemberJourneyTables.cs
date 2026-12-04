using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace VubesClub.Api.Infrastructure;

[DbContext(typeof(ClubDb))]
[Migration("202612040001_MemberJourney")]
public sealed class MemberJourneyTables : Migration
{
    // Üye veya katılım silinince ilgili satırlar da silinir; mevcut silme akışları değişmeden çalışır.
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
CREATE TABLE member_journey (
    id uuid PRIMARY KEY REFERENCES member(id) ON DELETE CASCADE,
    approved_at timestamptz,
    welcome_status text,
    welcome_at timestamptz,
    code_requested_at timestamptz,
    signed_in_at timestamptz,
    seen_at timestamptz,
    events_seen_at timestamptz
);
CREATE TABLE reminder_log (
    id uuid PRIMARY KEY,
    booking_id uuid NOT NULL REFERENCES booking_row(id) ON DELETE CASCADE,
    status text NOT NULL,
    sent_at timestamptz NOT NULL
);
CREATE INDEX ix_reminder_log_booking ON reminder_log (booking_id, sent_at);
""");

    protected override void Down(MigrationBuilder migration) =>
        throw new NotSupportedException("Restore a database backup to reverse this migration.");
}
