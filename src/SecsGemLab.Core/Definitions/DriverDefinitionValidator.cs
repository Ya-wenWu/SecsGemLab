namespace SecsGemLab.Core.Definitions;

/// <summary>Checks a definition and reports every problem at once, so a UI can mark all offending fields.</summary>
internal static class DriverDefinitionValidator
{
    public static IReadOnlyList<ValidationIssue> Validate(DriverDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var issues = new List<ValidationIssue>();

        if (string.IsNullOrWhiteSpace(definition.Name))
        {
            issues.Add(new("name", "EMPTY_NAME", "The definition needs a name."));
        }

        CheckCommunication(definition.Communication, issues);

        var variables = definition.Variables ?? [];
        var events = definition.Events ?? [];

        var variableIds = CheckVariables(variables, issues);
        CheckEvents(events, variableIds, issues);

        return issues;
    }

    private static void CheckCommunication(CommunicationSettings? settings, List<ValidationIssue> issues)
    {
        if (settings is null)
        {
            issues.Add(new("communication", "MISSING_COMMUNICATION", "Communication settings are required."));
            return;
        }

        if (string.IsNullOrWhiteSpace(settings.Address))
        {
            issues.Add(new("communication.address", "INVALID_ADDRESS", "The address must not be empty."));
        }

        if (settings.Port is < 1 or > 65535)
        {
            issues.Add(new("communication.port", "INVALID_PORT", "The port must be between 1 and 65535."));
        }

        if (settings.LinkTestIntervalSeconds < 0)
        {
            issues.Add(new("communication.linkTestIntervalSeconds", "INVALID_TIMEOUT", "The link test interval must not be negative (0 disables it)."));
        }

        var timeouts = settings.Timeouts ?? new TimeoutSettings();
        (string Name, int Value)[] timers =
        [
            ("t3ReplySeconds", timeouts.T3ReplySeconds),
            ("t5ConnectSeparationSeconds", timeouts.T5ConnectSeparationSeconds),
            ("t6ControlTransactionSeconds", timeouts.T6ControlTransactionSeconds),
            ("t7NotSelectedSeconds", timeouts.T7NotSelectedSeconds),
            ("t8IntercharacterSeconds", timeouts.T8IntercharacterSeconds),
        ];

        foreach (var (name, value) in timers)
        {
            if (value <= 0)
            {
                issues.Add(new($"communication.timeouts.{name}", "INVALID_TIMEOUT", "Timeouts must be positive."));
            }
        }
    }

    private static HashSet<uint> CheckVariables(IReadOnlyList<VariableDefinition> variables, List<ValidationIssue> issues)
    {
        var ids = new HashSet<uint>();

        for (var i = 0; i < variables.Count; i++)
        {
            var variable = variables[i];

            if (!ids.Add(variable.Id))
            {
                issues.Add(new($"variables[{i}].id", "DUPLICATE_VARIABLE_ID", $"Variable ID {variable.Id} is used more than once."));
            }

            if (string.IsNullOrWhiteSpace(variable.Name))
            {
                issues.Add(new($"variables[{i}].name", "EMPTY_NAME", "A variable needs a name."));
            }

            if (variable is { Kind: VariableKind.Status, Writable: true })
            {
                issues.Add(new($"variables[{i}].writable", "STATUS_NOT_WRITABLE", "A status variable is read-only."));
            }
        }

        return ids;
    }

    private static void CheckEvents(IReadOnlyList<EventDefinition> events, HashSet<uint> variableIds, List<ValidationIssue> issues)
    {
        var eventIds = new HashSet<uint>();
        var reportIds = new HashSet<uint>();

        for (var i = 0; i < events.Count; i++)
        {
            var current = events[i];

            if (!eventIds.Add(current.Id))
            {
                issues.Add(new($"events[{i}].id", "DUPLICATE_EVENT_ID", $"Event ID {current.Id} is used more than once."));
            }

            if (string.IsNullOrWhiteSpace(current.Name))
            {
                issues.Add(new($"events[{i}].name", "EMPTY_NAME", "An event needs a name."));
            }

            var reports = current.Reports ?? [];
            for (var j = 0; j < reports.Count; j++)
            {
                CheckReport(reports[j], $"events[{i}].reports[{j}]", variableIds, reportIds, issues);
            }
        }
    }

    private static void CheckReport(
        ReportSpec report,
        string path,
        HashSet<uint> variableIds,
        HashSet<uint> reportIds,
        List<ValidationIssue> issues)
    {
        if (!reportIds.Add(report.Id))
        {
            issues.Add(new($"{path}.id", "DUPLICATE_REPORT_ID", $"Report ID {report.Id} is used more than once."));
        }

        var variables = report.VariableIds ?? [];
        if (variables.Count == 0)
        {
            issues.Add(new($"{path}.variableIds", "EMPTY_REPORT", "A report must carry at least one variable."));
        }

        for (var k = 0; k < variables.Count; k++)
        {
            if (!variableIds.Contains(variables[k]))
            {
                issues.Add(new($"{path}.variableIds[{k}]", "UNKNOWN_VARIABLE", $"Variable {variables[k]} is not defined."));
            }
        }
    }
}
