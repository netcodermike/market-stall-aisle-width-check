using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static object Analyze(JsonElement input)
{
    var names = new HashSet<string>(StringComparer.Ordinal);
    var rectangles = input.GetProperty("stalls").EnumerateArray().Select(item =>
    {
        string id = RequiredText(item, "id"), row = RequiredText(item, "row");
        decimal x = ReadNumber(item, "x"), y = ReadNumber(item, "y");
        decimal width = ReadNumber(item, "width"), depth = ReadNumber(item, "depth");
        if (!names.Add(id) || row is not ("lower" or "upper") || width <= 0 || depth <= 0)
            throw new ArgumentException("Use unique IDs, lower or upper rows, and positive dimensions.");
        return new Stall(id, row, x, y, x + width, y + depth);
    }).ToArray();
    if (rectangles.Length is < 1 or > 400)
        throw new ArgumentException("Provide between one and 400 rectangles.");

    var intersections = new List<object>();
    for (int i = 0; i < rectangles.Length; i++)
    for (int j = i + 1; j < rectangles.Length; j++)
    {
        var a = rectangles[i];
        var b = rectangles[j];
        decimal dx = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
        decimal dy = Math.Min(a.Top, b.Top) - Math.Max(a.Bottom, b.Bottom);
        if (dx > 0 && dy > 0)
            intersections.Add(new { First = a.Id, Second = b.Id, Area = dx * dy });
    }

    decimal[] edges = rectangles.SelectMany(p => new[] { p.Left, p.Right }).Distinct().Order().ToArray();
    var spans = new List<AisleSpan>();
    for (int i = 1; i < edges.Length; i++)
    {
        decimal from = edges[i - 1], to = edges[i];
        var active = rectangles.Where(r => r.Left <= from && r.Right >= to).ToArray();
        var lower = active.Where(r => r.Row == "lower").MaxBy(r => r.Top);
        var upper = active.Where(r => r.Row == "upper").MinBy(r => r.Bottom);
        decimal? gap = lower is null || upper is null ? null : upper.Bottom - lower.Top;
        spans.Add(new AisleSpan(from, to, lower?.Id, upper?.Id, gap, gap is decimal g ? Math.Max(0, g) : null));
    }

    decimal? narrowest = spans.Min(span => span.OpenWidth);
    return new
    {
        Intersections = intersections, NarrowestOpenWidth = narrowest,
        Constrictions = spans.Where(span => narrowest.HasValue && span.OpenWidth == narrowest),
        Spans = spans
    };
}

static decimal ReadNumber(JsonElement item, string field)
{
    decimal value = item.GetProperty(field).GetDecimal();
    if (value is < -1_000_000 or > 1_000_000)
        throw new ArgumentException("Coordinates and dimensions must be within one million units.");
    return value;
}

sealed record Stall(string Id, string Row, decimal Left, decimal Bottom, decimal Right, decimal Top);
sealed record AisleSpan(decimal FromX, decimal ToX, string? Lower, string? Upper, decimal? SignedGap, decimal? OpenWidth);
