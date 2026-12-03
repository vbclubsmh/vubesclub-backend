namespace VubesClub.Api.Contracts;

/// <summary>
/// Başvuru alındı. <paramref name="Tokens"/> yalnız başvurunun durumunu görmek ve başvuruyu silmek içindir;
/// üyelik onaylanana kadar başka hiçbir uca erişemez.
/// </summary>
public sealed record ApplicationReceived(string NextAction, Tokens Tokens);
