namespace SecsGemLab.Core.Definitions;

/// <summary>One problem found in a definition. <see cref="Path"/> is a JSON path such as <c>events[0].reports[1].variableIds[2]</c>.</summary>
internal sealed record ValidationIssue(string Path, string Code, string Message);
