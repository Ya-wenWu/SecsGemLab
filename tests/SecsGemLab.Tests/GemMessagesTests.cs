using SecsGemLab.Core.Gem;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Tests;

public class GemMessagesTests
{
    [Fact]
    public void EstablishCommunications_RoundTrips()
    {
        var reply = GemMessages.ParseEstablishCommunicationsResponse(
            GemMessages.EstablishCommunicationsResponse(CommAck.Accepted, "ETCH", "1.2"));

        Assert.Equal(0, reply.Code);
        Assert.Equal("ETCH", reply.Mdln);
        Assert.Equal("1.2", reply.SoftRev);
    }

    [Fact]
    public void OnLineResponse_ParsesTheAckCode()
    {
        Assert.Equal(2, GemMessages.ParseOnLineResponse(GemMessages.OnLineResponse(OnlineAck.AlreadyOnline)));
    }

    [Fact]
    public void DefineReport_RoundTrips()
    {
        var frame = GemMessages.DefineReport(9, [new ReportDefinition(2, [10u, 11u])]);

        var parsed = GemMessages.ParseDefineReport(frame);

        Assert.Equal(9u, parsed.DataId);
        var report = Assert.Single(parsed.Reports);
        Assert.Equal(2u, report.ReportId);
        Assert.Equal([10u, 11u], report.VariableIds);
    }

    [Fact]
    public void LinkEventReport_RoundTrips()
    {
        var parsed = GemMessages.ParseLinkEventReport(GemMessages.LinkEventReport(3, [new EventLink(100, [2u])]));

        var link = Assert.Single(parsed.Links);
        Assert.Equal(100u, link.EventId);
        Assert.Equal([2u], link.ReportIds);
    }

    [Fact]
    public void EnableEvents_RoundTrips()
    {
        var parsed = GemMessages.ParseEnableEvents(GemMessages.EnableEvents(false, [1u, 2u]));

        Assert.False(parsed.Enable);
        Assert.Equal([1u, 2u], parsed.EventIds);
    }

    [Fact]
    public void EventReport_RoundTrips()
    {
        var frame = GemMessages.EventReport(5, 1000, [new ReportData(2, [SecsNode.U1(3)])]);

        var parsed = GemMessages.ParseEventReport(frame);

        Assert.Equal(5u, parsed.DataId);
        Assert.Equal(1000u, parsed.EventId);
        var report = Assert.Single(parsed.Reports);
        Assert.Equal(SecsNode.U1(3), Assert.Single(report.Values));
    }

    [Fact]
    public void Parsers_RejectTheWrongMessage()
    {
        _ = Assert.Throws<SecsFormatException>(() => GemMessages.ParseEventReport(GemMessages.OnLineRequest()));
        _ = Assert.Throws<SecsFormatException>(() => GemMessages.ParseOnLineResponse(GemMessages.EventReportResponse(0)));
    }

    [Fact]
    public void ParseEventReport_RejectsAMalformedBody()
    {
        var frame = new SecsFrame(6, 11, true, SecsNode.List(SecsNode.Ascii("not a data id")));

        _ = Assert.Throws<SecsFormatException>(() => GemMessages.ParseEventReport(frame));
    }
}
