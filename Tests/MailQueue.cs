using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using VubesClub.Api.Modules.Identity;

namespace VubesClub.Verification;

/// <summary>Yavaş ve ilk denemede hata veren taşıyıcı: sıranın isteği bekletmediğini ve yeniden denediğini sınar.</summary>
internal sealed class FlakyTransport : IMailSender
{
    private readonly object gate = new();
    private readonly HashSet<string> refused = [];
    private int active;

    public int Peak { get; private set; }
    public int Delivered { get; private set; }
    public bool IsConfigured => true;

    public async Task SendAsync(string to, string? toName, string subject, string html, string text, CancellationToken ct)
    {
        lock (gate) Peak = Math.Max(Peak, ++active);
        try
        {
            await Task.Delay(150, ct);
            lock (gate)
            {
                if (refused.Add(to)) throw new IOException("temporary");
                Delivered++;
            }
        }
        finally
        {
            lock (gate) active--;
        }
    }
}

internal static class MailQueue
{
    public static async Task Run()
    {
        var transport = new FlakyTransport();
        var queue = new QueuedMailSender(transport, NullLogger<QueuedMailSender>.Instance, [TimeSpan.FromMilliseconds(50)]);
        await queue.StartAsync(default);

        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 20; i++) await queue.SendAsync($"uye{i}@example.com", null, "konu", "<p>x</p>", "x", default);
        Checks.Require(watch.ElapsedMilliseconds < 100, "Queued e-mail made the request wait.");

        while (transport.Delivered < 20 && watch.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(25);
        Checks.Require(transport.Delivered == 20, "Queued e-mails were not all delivered after a temporary failure.");
        Checks.Require(transport.Peak <= 4, "Too many parallel mail connections.");
        await queue.StopAsync(default);
        Checks.Passed("e-mail queue returns immediately, limits parallel sends and retries temporary failures");
    }
}
