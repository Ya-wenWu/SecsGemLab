using SecsGemLab.Core.Definitions;

namespace SecsGemLab.Tests;

public class DriverDefinitionTests
{
    private static DriverDefinition Valid() => new()
    {
        Name = "Test",
        Variables =
        [
            new VariableDefinition { Id = 1, Name = "A", Kind = VariableKind.Status, Format = ValueFormat.U1, Writable = false },
            new VariableDefinition { Id = 2, Name = "B", Kind = VariableKind.Data, Format = ValueFormat.F8 },
        ],
        Events =
        [
            new EventDefinition
            {
                Id = 10,
                Name = "E",
                Reports = [new ReportSpec { Id = 5, VariableIds = [2, 1] }],
            },
        ],
    };

    private static string[] Codes(DriverDefinition definition) =>
        [.. DriverDefinitionValidator.Validate(definition).Select(i => i.Code)];

    [Fact]
    public async Task TutorialSample_LoadsAndIsValid()
    {
        var result = await DriverDefinitionLoader.LoadFileAsync(
            RepositoryRoot.Combine("samples/etch-01.driver.json"),
            CancellationToken.None);

        Assert.True(result.Succeeded, string.Join("; ", result.Issues.Select(i => $"{i.Path} {i.Code}")));

        var definition = result.Definition!;
        var variable = Assert.Single(definition.Variables);
        Assert.Equal(2011u, variable.Id);
        Assert.Equal("Status", variable.Name);
        Assert.Equal(VariableKind.Status, variable.Kind);
        Assert.Equal(ValueFormat.U1, variable.Format);
        Assert.False(variable.Writable);

        var evt = Assert.Single(definition.Events);
        Assert.Equal(1000u, evt.Id);
        Assert.True(evt.Enabled);

        var report = Assert.Single(evt.Reports);
        Assert.Equal(2u, report.Id);
        Assert.Equal(new[] { 2011u }, report.VariableIds.ToArray());

        Assert.Equal(5000, definition.Communication.Port);
        Assert.Equal(ConnectionMode.Active, definition.Communication.Mode);
    }

    [Fact]
    public void RoundTrip_PreservesReportOrder()
    {
        var definition = Valid() with
        {
            Variables = [.. Enumerable.Range(1, 9).Select(i => new VariableDefinition { Id = (uint)i, Name = $"V{i}", Kind = VariableKind.Data, Format = ValueFormat.U1 })],
            Events = [new EventDefinition { Id = 1, Name = "E", Reports = [new ReportSpec { Id = 1, VariableIds = [5, 3, 9] }] }],
        };

        var parsed = DriverDefinitionLoader.Parse(DriverDefinitionLoader.ToJson(definition));

        Assert.True(parsed.Succeeded);
        Assert.Equal(new[] { 5u, 3u, 9u }, parsed.Definition!.Events[0].Reports[0].VariableIds.ToArray());
    }

    [Fact]
    public void ValidDefinition_HasNoIssues() => Assert.Empty(DriverDefinitionValidator.Validate(Valid()));

    [Fact]
    public void ReportWithUnknownVariable_IsReportedAtTheExactPath()
    {
        var definition = Valid() with
        {
            Events = [new EventDefinition { Id = 10, Name = "E", Reports = [new ReportSpec { Id = 5, VariableIds = [1, 9999] }] }],
        };

        var issue = Assert.Single(DriverDefinitionValidator.Validate(definition));

        Assert.Equal("UNKNOWN_VARIABLE", issue.Code);
        Assert.Equal("events[0].reports[0].variableIds[1]", issue.Path);
    }

    [Fact]
    public void DuplicateVariableId_IsReported()
    {
        var definition = Valid() with
        {
            Variables =
            [
                new VariableDefinition { Id = 2011, Name = "A", Format = ValueFormat.U1 },
                new VariableDefinition { Id = 2011, Name = "B", Format = ValueFormat.U1 },
            ],
            Events = [],
        };

        Assert.Contains("DUPLICATE_VARIABLE_ID", Codes(definition));
    }

    [Fact]
    public void DuplicateEventId_IsReported()
    {
        var definition = Valid() with
        {
            Events =
            [
                new EventDefinition { Id = 1, Name = "A" },
                new EventDefinition { Id = 1, Name = "B" },
            ],
        };

        Assert.Contains("DUPLICATE_EVENT_ID", Codes(definition));
    }

    [Fact]
    public void ReportIdReusedByAnotherEvent_IsReported()
    {
        var report = new ReportSpec { Id = 7, VariableIds = [1] };
        var definition = Valid() with
        {
            Events =
            [
                new EventDefinition { Id = 1, Name = "A", Reports = [report] },
                new EventDefinition { Id = 2, Name = "B", Reports = [report] },
            ],
        };

        Assert.Contains("DUPLICATE_REPORT_ID", Codes(definition));
    }

    [Fact]
    public void WritableStatusVariable_IsReported()
    {
        var definition = Valid() with
        {
            Variables = [new VariableDefinition { Id = 1, Name = "S", Kind = VariableKind.Status, Format = ValueFormat.U1, Writable = true }],
            Events = [],
        };

        Assert.Contains("STATUS_NOT_WRITABLE", Codes(definition));
    }

    [Fact]
    public void EmptyReport_IsReported()
    {
        var definition = Valid() with
        {
            Events = [new EventDefinition { Id = 1, Name = "A", Reports = [new ReportSpec { Id = 1 }] }],
        };

        Assert.Contains("EMPTY_REPORT", Codes(definition));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    public void PortOutOfRange_IsReported(int port)
    {
        var definition = Valid() with { Communication = new CommunicationSettings { Port = port } };

        Assert.Contains("INVALID_PORT", Codes(definition));
    }

    [Fact]
    public void NonPositiveTimeout_IsReported()
    {
        var definition = Valid() with
        {
            Communication = new CommunicationSettings { Timeouts = new TimeoutSettings { T3ReplySeconds = 0 } },
        };

        var issue = Assert.Single(DriverDefinitionValidator.Validate(definition));

        Assert.Equal("communication.timeouts.t3ReplySeconds", issue.Path);
    }

    [Fact]
    public void Validation_ReportsEveryProblemAtOnce()
    {
        var definition = new DriverDefinition
        {
            Name = " ",
            Communication = new CommunicationSettings { Port = 0 },
        };

        var codes = Codes(definition);

        Assert.Contains("EMPTY_NAME", codes);
        Assert.Contains("INVALID_PORT", codes);
    }

    [Fact]
    public void Parse_ReturnsAnIssueForBrokenJson()
    {
        var result = DriverDefinitionLoader.Parse("{ \"name\": ");

        Assert.False(result.Succeeded);
        Assert.Equal("INVALID_JSON", Assert.Single(result.Issues).Code);
    }

    [Fact]
    public void Parse_ReturnsAnIssueForAnUnknownFormat()
    {
        var result = DriverDefinitionLoader.Parse("""{ "name": "x", "variables": [ { "id": 1, "name": "v", "format": "U99" } ] }""");

        Assert.Equal("INVALID_JSON", Assert.Single(result.Issues).Code);
    }

    [Fact]
    public async Task LoadFile_RefusesOversizedFilesBeforeParsing()
    {
        var path = Path.Combine(Path.GetTempPath(), $"definition-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, new string(' ', (int)DriverDefinitionLoader.MaxFileBytes + 1));

            var result = await DriverDefinitionLoader.LoadFileAsync(path, CancellationToken.None);

            Assert.Equal("FILE_TOO_LARGE", Assert.Single(result.Issues).Code);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LoadFile_ReportsAMissingFile()
    {
        var result = await DriverDefinitionLoader.LoadFileAsync(Path.Combine(Path.GetTempPath(), "does-not-exist.json"), CancellationToken.None);

        Assert.Equal("FILE_NOT_FOUND", Assert.Single(result.Issues).Code);
    }
}
