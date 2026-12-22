namespace HitokotoTaskbar.Core;

public static class DisplayQuoteCache
{
    public static IReadOnlyDictionary<string, HitokotoQuote> Select(AppSettings settings, IReadOnlyList<string> devices)
    {
        var result = new Dictionary<string, HitokotoQuote>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < devices.Count; i++)
        {
            var device = devices[i];
            var quote = settings.LastQuotesByDisplay.GetValueOrDefault(device) ?? (i == 0 ? settings.LastQuote : null);
            // The original single-quote cache can seed the first display, never all of them.
            if (quote is not null && !result.Values.Any(quote.Matches)) result.TryAdd(device, quote);
        }
        return result;
    }
}
