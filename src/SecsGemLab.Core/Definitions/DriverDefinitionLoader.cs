using System.Text.Json;
using System.Text.Json.Serialization;

namespace SecsGemLab.Core.Definitions;

/// <summary>Outcome of loading a definition: either a valid definition or the list of problems.</summary>
internal sealed record DefinitionLoadResult(DriverDefinition? Definition, IReadOnlyList<ValidationIssue> Issues)
{
    public bool Succeeded => Definition is not null && Issues.Count == 0;
}

/// <summary>Reads and writes definitions as JSON. Loading never throws for bad input; it returns issues.</summary>
internal static class DriverDefinitionLoader
{
    /// <summary>Larger files are refused before they are read.</summary>
    public const long MaxFileBytes = 1024 * 1024;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string ToJson(DriverDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return JsonSerializer.Serialize(definition, Options);
    }

    public static DefinitionLoadResult Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        if (json.Length > MaxFileBytes)
        {
            return Failure("$", "FILE_TOO_LARGE", "The definition is larger than 1 MiB.");
        }

        DriverDefinition? definition;
        try
        {
            definition = JsonSerializer.Deserialize<DriverDefinition>(json, Options);
        }
        catch (JsonException ex)
        {
            return Failure(ex.Path ?? "$", "INVALID_JSON", ex.Message);
        }

        return definition is null
            ? Failure("$", "INVALID_JSON", "The document is empty.")
            : new DefinitionLoadResult(definition, DriverDefinitionValidator.Validate(definition));
    }

    public static async Task<DefinitionLoadResult> LoadFileAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var info = new FileInfo(path);
        if (!info.Exists)
        {
            return Failure("$", "FILE_NOT_FOUND", "The definition file does not exist.");
        }

        if (info.Length > MaxFileBytes)
        {
            return Failure("$", "FILE_TOO_LARGE", "The definition file is larger than 1 MiB.");
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return Parse(json);
    }

    private static DefinitionLoadResult Failure(string path, string code, string message) =>
        new(null, [new ValidationIssue(path, code, message)]);
}
