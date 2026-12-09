using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SecsGemLab.Core.Definitions;

namespace SecsGemLab.Core.States;

internal sealed record E10MappingLoadResult(E10Mapping? Mapping, IReadOnlyList<ValidationIssue> Issues)
{
    public bool Succeeded => Mapping is not null && Issues.Count == 0;
}

/// <summary>Reads the mapping file. Bad input produces issues, never an exception.</summary>
internal static class E10MappingLoader
{
    private const long MaxBytes = 64 * 1024;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() },
    };

    public static E10MappingLoadResult Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        if (json.Length > MaxBytes)
        {
            return Fail("$", "FILE_TOO_LARGE", "The mapping is larger than 64 KiB.");
        }

        FileShape? file;
        try
        {
            file = JsonSerializer.Deserialize<FileShape>(json, Options);
        }
        catch (JsonException ex)
        {
            return Fail(ex.Path ?? "$", "INVALID_JSON", ex.Message);
        }

        if (file is null)
        {
            return Fail("$", "INVALID_JSON", "The document is empty.");
        }

        var issues = new List<ValidationIssue>();
        if (file.Event == 0)
        {
            issues.Add(new ValidationIssue("event", "INVALID_ID", "The event ID must be set."));
        }

        if (file.Variable == 0)
        {
            issues.Add(new ValidationIssue("variable", "INVALID_ID", "The variable ID must be set."));
        }

        var map = new Dictionary<long, E10State>();
        foreach (var (key, state) in file.Map)
        {
            if (!long.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                issues.Add(new ValidationIssue($"map.{key}", "INVALID_KEY", "Map keys must be whole numbers."));
            }
            else
            {
                map[value] = state;
            }
        }

        if (file.Map.Count == 0)
        {
            issues.Add(new ValidationIssue("map", "EMPTY_MAP", "The map needs at least one entry."));
        }

        if (!UnknownValuePolicy.TryParse(file.OnUnknown, out var policy))
        {
            issues.Add(new ValidationIssue("onUnknown", "INVALID_POLICY", "Use Reject, Ignore or Fallback:<state>."));
        }

        return issues.Count > 0
            ? new E10MappingLoadResult(null, issues)
            : new E10MappingLoadResult(new E10Mapping(file.Event, file.Variable, map, policy), []);
    }

    public static async Task<E10MappingLoadResult> LoadFileAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var info = new FileInfo(path);
        if (!info.Exists)
        {
            return Fail("$", "FILE_NOT_FOUND", "The mapping file does not exist.");
        }

        if (info.Length > MaxBytes)
        {
            return Fail("$", "FILE_TOO_LARGE", "The mapping file is larger than 64 KiB.");
        }

        return Parse(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false));
    }

    private static E10MappingLoadResult Fail(string path, string code, string message) =>
        new(null, [new ValidationIssue(path, code, message)]);

    private sealed class FileShape
    {
        public uint Event { get; init; }

        public uint Variable { get; init; }

        public Dictionary<string, E10State> Map { get; init; } = [];

        public string? OnUnknown { get; init; }
    }
}
