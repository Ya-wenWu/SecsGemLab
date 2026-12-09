using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Core.Gem;

/// <summary>COMMACK of S1F14.</summary>
internal enum CommAck : byte
{
    Accepted = 0,
    Denied = 1,
}

internal sealed record CommAckReply(byte Code, string? Mdln, string? SoftRev);

internal sealed record DefineReportRequest(uint DataId, IReadOnlyList<ReportDefinition> Reports);

internal sealed record LinkEventReportRequest(uint DataId, IReadOnlyList<EventLink> Links);

internal sealed record EnableEventsRequest(bool Enable, IReadOnlyList<uint> EventIds);

/// <summary>The values of one report inside an S6F11, in the order the equipment sent them.</summary>
internal sealed record ReportData(uint ReportId, IReadOnlyList<SecsNode> Values);

internal sealed record EventReportMessage(uint DataId, uint EventId, IReadOnlyList<ReportData> Reports);

/// <summary>
/// Builders and strict parsers for the GEM messages used to set up and receive event reports:
/// S1F13/14, S1F17/18, S2F33-38 and S6F11/12. Parsers throw <see cref="SecsFormatException"/>
/// for anything that does not have exactly the documented shape.
/// </summary>
internal static class GemMessages
{
    // ---- S1F13 / S1F14 ---------------------------------------------------------------------

    public static SecsFrame EstablishCommunicationsRequest() => new(1, 13, true, SecsNode.List());

    /// <summary>S1F14 from equipment: <c>L[COMMACK, L[MDLN, SOFTREV]]</c>.</summary>
    public static SecsFrame EstablishCommunicationsResponse(CommAck ack, string mdln, string softRev) =>
        new(1, 14, false, SecsNode.List(SecsNode.Binary((byte)ack), SecsNode.List(SecsNode.Ascii(mdln), SecsNode.Ascii(softRev))));

    /// <summary>S1F14 from the host: <c>L[COMMACK, L[]]</c>.</summary>
    public static SecsFrame EstablishCommunicationsResponseFromHost(CommAck ack) =>
        new(1, 14, false, SecsNode.List(SecsNode.Binary((byte)ack), SecsNode.List()));

    public static CommAckReply ParseEstablishCommunicationsResponse(SecsFrame frame)
    {
        Require(frame, 1, 14);
        var body = RequireList(frame, 2);
        var code = RequireByte(body.Children[0], "COMMACK");
        var identity = body.Children[1];
        if (!identity.IsList)
        {
            throw new SecsFormatException("S1F14: the second item must be a list.");
        }

        return identity.Children.Count switch
        {
            0 => new CommAckReply(code, null, null),
            2 => new CommAckReply(code, RequireAscii(identity.Children[0], "MDLN"), RequireAscii(identity.Children[1], "SOFTREV")),
            _ => throw new SecsFormatException("S1F14: MDLN and SOFTREV must both be present or both absent."),
        };
    }

    // ---- S1F17 / S1F18 ---------------------------------------------------------------------

    public static SecsFrame OnLineRequest() => new(1, 17, true);

    public static SecsFrame OnLineResponse(OnlineAck ack) => new(1, 18, false, SecsNode.Binary((byte)ack));

    public static byte ParseOnLineResponse(SecsFrame frame) => ParseAck(frame, 1, 18);

    // ---- S2F33 / S2F34 ---------------------------------------------------------------------

    public static SecsFrame DefineReport(uint dataId, IReadOnlyList<ReportDefinition> reports)
    {
        ArgumentNullException.ThrowIfNull(reports);

        var items = reports.Select(r => SecsNode.List(
            SecsNode.U4(r.ReportId),
            SecsNode.List(r.VariableIds.Select(v => SecsNode.U4(v)))));
        return new SecsFrame(2, 33, true, SecsNode.List(SecsNode.U4(dataId), SecsNode.List(items)));
    }

    public static SecsFrame DefineReportResponse(DefineReportAck ack) => new(2, 34, false, SecsNode.Binary((byte)ack));

    public static DefineReportRequest ParseDefineReport(SecsFrame frame)
    {
        Require(frame, 2, 33);
        var body = RequireList(frame, 2);
        var dataId = RequireId(body.Children[0], "DATAID");
        var list = RequireListNode(body.Children[1], "report list");

        var reports = new List<ReportDefinition>(list.Children.Count);
        foreach (var entry in list.Children)
        {
            var pair = RequireListNode(entry, "report", 2);
            var reportId = RequireId(pair.Children[0], "RPTID");
            var variables = RequireListNode(pair.Children[1], "variable list");
            reports.Add(new ReportDefinition(reportId, [.. variables.Children.Select(v => RequireId(v, "VID"))]));
        }

        return new DefineReportRequest(dataId, reports);
    }

    public static byte ParseDefineReportResponse(SecsFrame frame) => ParseAck(frame, 2, 34);

    // ---- S2F35 / S2F36 ---------------------------------------------------------------------

    public static SecsFrame LinkEventReport(uint dataId, IReadOnlyList<EventLink> links)
    {
        ArgumentNullException.ThrowIfNull(links);

        var items = links.Select(l => SecsNode.List(
            SecsNode.U4(l.EventId),
            SecsNode.List(l.ReportIds.Select(r => SecsNode.U4(r)))));
        return new SecsFrame(2, 35, true, SecsNode.List(SecsNode.U4(dataId), SecsNode.List(items)));
    }

    public static SecsFrame LinkEventReportResponse(LinkReportAck ack) => new(2, 36, false, SecsNode.Binary((byte)ack));

    public static LinkEventReportRequest ParseLinkEventReport(SecsFrame frame)
    {
        Require(frame, 2, 35);
        var body = RequireList(frame, 2);
        var dataId = RequireId(body.Children[0], "DATAID");
        var list = RequireListNode(body.Children[1], "link list");

        var links = new List<EventLink>(list.Children.Count);
        foreach (var entry in list.Children)
        {
            var pair = RequireListNode(entry, "link", 2);
            var eventId = RequireId(pair.Children[0], "CEID");
            var reports = RequireListNode(pair.Children[1], "report id list");
            links.Add(new EventLink(eventId, [.. reports.Children.Select(r => RequireId(r, "RPTID"))]));
        }

        return new LinkEventReportRequest(dataId, links);
    }

    public static byte ParseLinkEventReportResponse(SecsFrame frame) => ParseAck(frame, 2, 36);

    // ---- S2F37 / S2F38 ---------------------------------------------------------------------

    public static SecsFrame EnableEvents(bool enable, IReadOnlyList<uint> eventIds)
    {
        ArgumentNullException.ThrowIfNull(eventIds);

        return new SecsFrame(2, 37, true, SecsNode.List(SecsNode.Bool(enable), SecsNode.List(eventIds.Select(e => SecsNode.U4(e)))));
    }

    public static SecsFrame EnableEventsResponse(EnableEventAck ack) => new(2, 38, false, SecsNode.Binary((byte)ack));

    public static EnableEventsRequest ParseEnableEvents(SecsFrame frame)
    {
        Require(frame, 2, 37);
        var body = RequireList(frame, 2);

        var flag = body.Children[0];
        if (flag.IsList || flag.Format is not (ValueFormat.Boolean or ValueFormat.B) || flag.Integers.Count != 1)
        {
            throw new SecsFormatException("S2F37: CEED must be a single boolean.");
        }

        var ids = RequireListNode(body.Children[1], "event list");
        return new EnableEventsRequest(flag.Integers[0] != 0, [.. ids.Children.Select(e => RequireId(e, "CEID"))]);
    }

    public static byte ParseEnableEventsResponse(SecsFrame frame) => ParseAck(frame, 2, 38);

    // ---- S6F11 / S6F12 ---------------------------------------------------------------------

    public static SecsFrame EventReport(uint dataId, uint eventId, IReadOnlyList<ReportData> reports)
    {
        ArgumentNullException.ThrowIfNull(reports);

        var items = reports.Select(r => SecsNode.List(SecsNode.U4(r.ReportId), SecsNode.List(r.Values)));
        return new SecsFrame(6, 11, true, SecsNode.List(SecsNode.U4(dataId), SecsNode.U4(eventId), SecsNode.List(items)));
    }

    public static SecsFrame EventReportResponse(byte ackc6) => new(6, 12, false, SecsNode.Binary(ackc6));

    public static EventReportMessage ParseEventReport(SecsFrame frame)
    {
        Require(frame, 6, 11);
        var body = RequireList(frame, 3);
        var dataId = RequireId(body.Children[0], "DATAID");
        var eventId = RequireId(body.Children[1], "CEID");
        var list = RequireListNode(body.Children[2], "report list");

        var reports = new List<ReportData>(list.Children.Count);
        foreach (var entry in list.Children)
        {
            var pair = RequireListNode(entry, "report", 2);
            var reportId = RequireId(pair.Children[0], "RPTID");
            var values = RequireListNode(pair.Children[1], "value list");
            reports.Add(new ReportData(reportId, [.. values.Children]));
        }

        return new EventReportMessage(dataId, eventId, reports);
    }

    public static byte ParseEventReportResponse(SecsFrame frame) => ParseAck(frame, 6, 12);

    // ---- helpers ---------------------------------------------------------------------------

    private static byte ParseAck(SecsFrame frame, int stream, int function)
    {
        Require(frame, stream, function);
        if (frame.Body is null)
        {
            throw new SecsFormatException($"S{stream}F{function}: the acknowledge code is missing.");
        }

        return RequireByte(frame.Body, $"S{stream}F{function} acknowledge");
    }

    private static void Require(SecsFrame frame, int stream, int function)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (!frame.Is(stream, function))
        {
            throw new SecsFormatException($"Expected S{stream}F{function} but received {frame.Name}.");
        }
    }

    private static SecsNode RequireList(SecsFrame frame, int count)
    {
        if (frame.Body is not { IsList: true } body || body.Children.Count != count)
        {
            throw new SecsFormatException($"{frame.Name}: the body must be a list of {count} items.");
        }

        return body;
    }

    private static SecsNode RequireListNode(SecsNode node, string what, int? count = null)
    {
        if (!node.IsList || (count is not null && node.Children.Count != count))
        {
            throw new SecsFormatException($"The {what} must be a list{(count is null ? string.Empty : $" of {count} items")}.");
        }

        return node;
    }

    private static uint RequireId(SecsNode node, string what) =>
        node.TryGetId(out var id)
            ? id
            : throw new SecsFormatException($"{what} must be a single non-negative integer.");

    private static byte RequireByte(SecsNode node, string what)
    {
        if (node.IsList || node.Format is not (ValueFormat.B or ValueFormat.U1) || node.Integers.Count != 1)
        {
            throw new SecsFormatException($"{what} must be a single byte.");
        }

        return (byte)node.Integers[0];
    }

    private static string RequireAscii(SecsNode node, string what) =>
        node is { IsList: false, Format: ValueFormat.A }
            ? node.Text
            : throw new SecsFormatException($"{what} must be an ASCII item.");
}
