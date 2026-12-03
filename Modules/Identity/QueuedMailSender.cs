using System.Threading.Channels;

namespace VubesClub.Api.Modules.Identity;

/// <summary>
/// E-postaları sıraya alır: istek SMTP'yi beklemez ve veritabanı bağlantısı gönderim boyunca tutulmaz.
/// Aynı anda en çok <see cref="Workers"/> ileti gönderilir; geçici hatada ileti bir süre sonra yeniden denenir.
/// </summary>
public sealed class QueuedMailSender(IMailSender transport, ILogger<QueuedMailSender> logger,
    TimeSpan[]? retryDelays = null) : IMailSender, IHostedService
{
    private const int Workers = 4;

    private sealed record Letter(string To, string? ToName, string Subject, string Html, string Text,
        IReadOnlyList<MailImage> Images, int Retried);

    private readonly TimeSpan[] delays = retryDelays ?? [TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(40)];
    private readonly Channel<Letter> queue = Channel.CreateUnbounded<Letter>();
    private readonly CancellationTokenSource stopping = new();
    private Task[] workers = [];

    public bool IsConfigured => transport.IsConfigured;

    public Task SendAsync(string to, string? toName, string subject, string html, string text, CancellationToken ct) =>
        SendAsync(to, toName, subject, html, text, [], ct);

    public Task SendAsync(string to, string? toName, string subject, string html, string text,
        IReadOnlyList<MailImage> images, CancellationToken ct)
    {
        // Yapılandırma eksikse (ya da sunucu kapanıyorsa) gönderim doğrudan yapılır; hata çağırana döner.
        if (transport.IsConfigured && queue.Writer.TryWrite(new Letter(to, toName, subject, html, text, images, 0)))
            return Task.CompletedTask;
        return transport.SendAsync(to, toName, subject, html, text, images, ct);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        workers = Enumerable.Range(0, Workers).Select(_ => Task.Run(Work)).ToArray();
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        // Sıradaki iletiler gönderilir; kapanış süresi dolarsa kalan gönderim kesilir.
        queue.Writer.TryComplete();
        try
        {
            await Task.WhenAll(workers).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Kapanışta {Count} e-posta gönderilemeden kaldı", queue.Reader.Count);
        }
        await stopping.CancelAsync();
    }

    private async Task Work()
    {
        await foreach (var letter in queue.Reader.ReadAllAsync())
        {
            try
            {
                await transport.SendAsync(letter.To, letter.ToName, letter.Subject, letter.Html, letter.Text,
                    letter.Images, stopping.Token);
            }
            catch (Exception failure)
            {
                if (letter.Retried < delays.Length && !stopping.IsCancellationRequested)
                    _ = Requeue(letter with { Retried = letter.Retried + 1 }, delays[letter.Retried]);
                else
                    // Alıcı adresi ve kod günlüğe yazılmaz.
                    logger.LogError("E-posta {Rounds} turda gönderilemedi ({Type})", letter.Retried + 1, failure.GetType().Name);
            }
        }
    }

    private async Task Requeue(Letter letter, TimeSpan delay)
    {
        try
        {
            await Task.Delay(delay, stopping.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        queue.Writer.TryWrite(letter);
    }
}
