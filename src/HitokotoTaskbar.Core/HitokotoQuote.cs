using System.Text.Json.Serialization;

namespace HitokotoTaskbar.Core;

/// <summary>A last-known-good sentence, retained across network failures and restarts.</summary>
public sealed record HitokotoQuote
{
    public string Text { get; init; } = "";
    public string? Source { get; init; }
    public string? Author { get; init; }
    public string? Uuid { get; init; }
    public DateTimeOffset FetchedAt { get; init; }

    public bool Matches(HitokotoQuote other) =>
        (!string.IsNullOrWhiteSpace(Uuid) && string.Equals(Uuid, other.Uuid, StringComparison.OrdinalIgnoreCase)) ||
        string.Concat(Text.Where(c => !char.IsWhiteSpace(c))) == string.Concat(other.Text.Where(c => !char.IsWhiteSpace(c)));

    [JsonIgnore]
    public string TooltipText
    {
        get
        {
            var credit = string.Join(" · ", new[] { Author, Source }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            return credit.Length == 0 ? Text : $"{Text}\n—— {credit}";
        }
    }
}
