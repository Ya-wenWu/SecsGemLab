using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Simulator;

/// <summary>
/// One step of a scenario. Exactly one of the members is set:
/// <c>wait</c> ("online" or "host-running"), <c>setVariable</c>, <c>raiseEvent</c> or <c>delayMs</c>.
/// </summary>
internal sealed record ScenarioStep
{
    public string? Wait { get; init; }

    public SetVariableStep? SetVariable { get; init; }

    public uint? RaiseEvent { get; init; }

    public int? DelayMs { get; init; }
}

internal sealed record SetVariableStep
{
    public uint Id { get; init; }

    /// <summary>A JSON number, string or boolean; it is converted to the format of the variable.</summary>
    public JsonElement Value { get; init; }
}

internal sealed record ScenarioScript
{
    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<ScenarioStep> Steps { get; init; } = [];
}

internal sealed record ScenarioLoadResult(ScenarioScript? Script, IReadOnlyList<ValidationIssue> Issues)
{
    public bool Succeeded => Script is not null && Issues.Count == 0;
}

internal static class ScenarioLoader
{
    private const long MaxBytes = 256 * 1024;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Parses a scenario and checks every step against the definition. Never throws for bad input.</summary>
    public static ScenarioLoadResult Parse(string json, DriverDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(definition);

        if (json.Length > MaxBytes)
        {
            return Fail("$", "FILE_TOO_LARGE", "The scenario is larger than 256 KiB.");
        }

        ScenarioScript? script;
        try
        {
            script = JsonSerializer.Deserialize<ScenarioScript>(json, Options);
        }
        catch (JsonException ex)
        {
            return Fail(ex.Path ?? "$", "INVALID_JSON", ex.Message);
        }

        if (script is null)
        {
            return Fail("$", "INVALID_JSON", "The document is empty.");
        }

        var variables = definition.Variables.ToDictionary(v => v.Id);
        var issues = new List<ValidationIssue>();
        for (var i = 0; i < script.Steps.Count; i++)
        {
            Check(script.Steps[i], $"steps[{i}]", variables, definition, issues);
        }

        return new ScenarioLoadResult(script, issues);
    }

    private static void Check(
        ScenarioStep step,
        string path,
        Dictionary<uint, VariableDefinition> variables,
        DriverDefinition definition,
        List<ValidationIssue> issues)
    {
        var kinds = new[] { step.Wait is not null, step.SetVariable is not null, step.RaiseEvent is not null, step.DelayMs is not null };
        if (kinds.Count(k => k) != 1)
        {
            issues.Add(new ValidationIssue(path, "STEP_KIND", "A step must contain exactly one action."));
            return;
        }

        if (step.Wait is not null and not ("online" or "host-running"))
        {
            issues.Add(new ValidationIssue($"{path}.wait", "UNKNOWN_WAIT", "Use \"online\" or \"host-running\"."));
        }

        if (step.DelayMs is < 0 or > 600_000)
        {
            issues.Add(new ValidationIssue($"{path}.delayMs", "INVALID_DELAY", "The delay must be between 0 and 600000 ms."));
        }

        if (step.RaiseEvent is { } eventId && definition.Events.All(e => e.Id != eventId))
        {
            issues.Add(new ValidationIssue($"{path}.raiseEvent", "UNKNOWN_EVENT", $"Event {eventId} is not in the definition."));
        }

        if (step.SetVariable is { } set)
        {
            if (!variables.TryGetValue(set.Id, out var variable))
            {
                issues.Add(new ValidationIssue($"{path}.setVariable.id", "UNKNOWN_VARIABLE", $"Variable {set.Id} is not in the definition."));
            }
            else if (!ScenarioValues.TryConvert(variable.Format, set.Value, out _))
            {
                issues.Add(new ValidationIssue($"{path}.setVariable.value", "INVALID_VALUE", $"The value does not fit {variable.Format}."));
            }
        }
    }

    private static ScenarioLoadResult Fail(string path, string code, string message) =>
        new(null, [new ValidationIssue(path, code, message)]);
}

internal static class ScenarioValues
{
    /// <summary>Converts a JSON value to the SECS item for <paramref name="format"/>. False when it does not fit.</summary>
    public static bool TryConvert(ValueFormat format, JsonElement json, out SecsNode node)
    {
        node = SecsNode.List();
        switch (format)
        {
            case ValueFormat.A when json.ValueKind == JsonValueKind.String:
                node = SecsNode.Ascii(json.GetString() ?? string.Empty);
                return true;
            case ValueFormat.Boolean when json.ValueKind is JsonValueKind.True or JsonValueKind.False:
                node = SecsNode.Bool(json.GetBoolean());
                return true;
            case ValueFormat.F4 or ValueFormat.F8 when json.ValueKind == JsonValueKind.Number:
                node = SecsNode.Float(format, json.GetDouble());
                return true;
            case ValueFormat.B when json.ValueKind == JsonValueKind.Number && json.TryGetByte(out var b):
                node = SecsNode.Binary(b);
                return true;
            case ValueFormat.A or ValueFormat.Boolean or ValueFormat.F4 or ValueFormat.F8 or ValueFormat.B:
                return false;
            default:
                if (json.ValueKind == JsonValueKind.Number && json.TryGetInt64(out var whole) && Fits(format, whole))
                {
                    node = SecsNode.Integer(format, whole);
                    return true;
                }

                return false;
        }
    }

    private static bool Fits(ValueFormat format, long value)
    {
        try
        {
            _ = SecsNode.Integer(format, value);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}

/// <summary>Plays a scenario against a running simulator. All waiting goes through the <see cref="TimeProvider"/>.</summary>
internal static class ScenarioRunner
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);

    public static async Task RunAsync(
        EquipmentSimulator simulator,
        DriverDefinition definition,
        ScenarioScript script,
        TimeProvider? timeProvider,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(script);

        var time = timeProvider ?? TimeProvider.System;
        var variables = definition.Variables.ToDictionary(v => v.Id);

        foreach (var step in script.Steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (step.Wait is { } wait)
            {
                while (!(wait == "online" ? simulator.IsOnLine : simulator.IsHostConfigured))
                {
                    await Task.Delay(PollInterval, time, cancellationToken).ConfigureAwait(false);
                }
            }
            else if (step.DelayMs is { } delay)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(delay), time, cancellationToken).ConfigureAwait(false);
            }
            else if (step.RaiseEvent is { } eventId)
            {
                _ = await simulator.RaiseEventAsync(eventId, cancellationToken).ConfigureAwait(false);
            }
            else if (step.SetVariable is { } set)
            {
                if (!ScenarioValues.TryConvert(variables[set.Id].Format, set.Value, out var node))
                {
                    throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"Variable {set.Id} cannot take that value."));
                }

                _ = await simulator.SetVariableAsync(set.Id, node, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
