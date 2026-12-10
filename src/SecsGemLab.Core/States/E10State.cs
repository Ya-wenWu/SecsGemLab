namespace SecsGemLab.Core.States;

/// <summary>The six equipment states of SEMI E10.</summary>
internal enum E10State
{
    Nonscheduled,
    UnscheduledDown,
    ScheduledDown,
    Engineering,
    Standby,
    Productive,
}
