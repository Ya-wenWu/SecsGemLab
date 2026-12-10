using System.Globalization;
using System.Text;
using SecsGemLab.Core.Definitions;

namespace SecsGemLab.Core.Secs;

/// <summary>
/// A SECS-II data item without any transport dependency: a list, or a typed value array.
/// Everything above the HSMS layer builds and reads messages through this type.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Major Code Smell",
    "S3453:Classes should not have only private constructors",
    Justification = "Instances are created through the validating factory methods.")]
internal sealed class SecsNode : IEquatable<SecsNode>
{
    private static readonly IReadOnlyList<SecsNode> NoChildren = [];
    private static readonly IReadOnlyList<Int128> NoIntegers = [];
    private static readonly IReadOnlyList<double> NoFloats = [];

    private SecsNode(
        bool isList,
        ValueFormat format,
        IReadOnlyList<SecsNode> children,
        string text,
        IReadOnlyList<Int128> integers,
        IReadOnlyList<double> floats)
    {
        IsList = isList;
        Format = format;
        Children = children;
        Text = text;
        Integers = integers;
        Floats = floats;
    }

    public bool IsList { get; }

    /// <summary>The value format. Meaningful only when <see cref="IsList"/> is false.</summary>
    public ValueFormat Format { get; }

    public IReadOnlyList<SecsNode> Children { get; }

    /// <summary>The characters of an ASCII item.</summary>
    public string Text { get; }

    /// <summary>The elements of a binary, boolean, signed or unsigned item (a boolean is 0 or 1).</summary>
    public IReadOnlyList<Int128> Integers { get; }

    /// <summary>The elements of a floating point item.</summary>
    public IReadOnlyList<double> Floats { get; }

    public int Count => IsList
        ? Children.Count
        : Format switch
        {
            ValueFormat.A => Text.Length,
            ValueFormat.F4 or ValueFormat.F8 => Floats.Count,
            _ => Integers.Count,
        };

    public Int128? FirstInteger => !IsList && Integers.Count > 0 ? Integers[0] : null;

    public static SecsNode List(params SecsNode[] children)
    {
        ArgumentNullException.ThrowIfNull(children);
        return new SecsNode(true, default, [.. children], string.Empty, NoIntegers, NoFloats);
    }

    public static SecsNode List(IEnumerable<SecsNode> children)
    {
        ArgumentNullException.ThrowIfNull(children);
        return new SecsNode(true, default, [.. children], string.Empty, NoIntegers, NoFloats);
    }

    public static SecsNode Ascii(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new SecsNode(false, ValueFormat.A, NoChildren, text, NoIntegers, NoFloats);
    }

    public static SecsNode Binary(params byte[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new SecsNode(false, ValueFormat.B, NoChildren, string.Empty, [.. values.Select(v => (Int128)v)], NoFloats);
    }

    public static SecsNode Bool(params bool[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new SecsNode(false, ValueFormat.Boolean, NoChildren, string.Empty, [.. values.Select(v => v ? Int128.One : Int128.Zero)], NoFloats);
    }

    /// <summary>Creates a signed or unsigned integer item. Every value must fit the format.</summary>
    public static SecsNode Integer(ValueFormat format, params Int128[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var (min, max) = RangeOf(format);
        foreach (var value in values)
        {
            if (value < min || value > max)
            {
                throw new ArgumentOutOfRangeException(nameof(values), value, $"The value does not fit {format}.");
            }
        }

        return new SecsNode(false, format, NoChildren, string.Empty, [.. values], NoFloats);
    }

    public static SecsNode U1(params byte[] values) => Integer(ValueFormat.U1, [.. values.Select(v => (Int128)v)]);

    public static SecsNode U2(params ushort[] values) => Integer(ValueFormat.U2, [.. values.Select(v => (Int128)v)]);

    public static SecsNode U4(params uint[] values) => Integer(ValueFormat.U4, [.. values.Select(v => (Int128)v)]);

    public static SecsNode Float(ValueFormat format, params double[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (format is not (ValueFormat.F4 or ValueFormat.F8))
        {
            throw new ArgumentOutOfRangeException(nameof(format), format, "Not a floating point format.");
        }

        return new SecsNode(false, format, NoChildren, string.Empty, NoIntegers, [.. values]);
    }

    public static bool IsIntegerFormat(ValueFormat format) =>
        format is ValueFormat.I1 or ValueFormat.I2 or ValueFormat.I4 or ValueFormat.I8
            or ValueFormat.U1 or ValueFormat.U2 or ValueFormat.U4 or ValueFormat.U8;

    /// <summary>Reads a single non-negative integer of any width, as used for identifiers (CEID, RPTID, ...).</summary>
    public bool TryGetId(out uint id)
    {
        id = 0;
        if (IsList || !IsIntegerFormat(Format) || Integers.Count != 1)
        {
            return false;
        }

        var value = Integers[0];
        if (value < 0 || value > uint.MaxValue)
        {
            return false;
        }

        id = (uint)value;
        return true;
    }

    /// <summary>A short single-line text such as <c>&lt;U1 4&gt;</c>, for logs and the UI.</summary>
    public string ToDisplayString()
    {
        if (IsList)
        {
            return $"L[{Children.Count}]";
        }

        return Format switch
        {
            ValueFormat.A => $"\"{Text}\"",
            ValueFormat.F4 or ValueFormat.F8 => string.Join(' ', Floats.Select(f => f.ToString("R", CultureInfo.InvariantCulture))),
            ValueFormat.Boolean => string.Join(' ', Integers.Select(i => i == 0 ? "false" : "true")),
            _ => string.Join(' ', Integers.Select(i => i.ToString(CultureInfo.InvariantCulture))),
        };
    }

    public bool Equals(SecsNode? other)
    {
        if (other is null || IsList != other.IsList)
        {
            return false;
        }

        if (IsList)
        {
            return Children.SequenceEqual(other.Children);
        }

        return Format == other.Format
            && string.Equals(Text, other.Text, StringComparison.Ordinal)
            && Integers.SequenceEqual(other.Integers)
            && Floats.SequenceEqual(other.Floats);
    }

    public override bool Equals(object? obj) => Equals(obj as SecsNode);

    public override int GetHashCode() => IsList
        ? HashCode.Combine(true, Children.Count)
        : HashCode.Combine(Format, Text, Integers.Count, Floats.Count);

    public override string ToString()
    {
        var builder = new StringBuilder();
        Sml.Append(builder, this, 0);
        return builder.ToString();
    }

    private static (Int128 Min, Int128 Max) RangeOf(ValueFormat format) => format switch
    {
        ValueFormat.I1 => (sbyte.MinValue, sbyte.MaxValue),
        ValueFormat.I2 => (short.MinValue, short.MaxValue),
        ValueFormat.I4 => (int.MinValue, int.MaxValue),
        ValueFormat.I8 => (long.MinValue, long.MaxValue),
        ValueFormat.U1 => (byte.MinValue, byte.MaxValue),
        ValueFormat.U2 => (ushort.MinValue, ushort.MaxValue),
        ValueFormat.U4 => (uint.MinValue, uint.MaxValue),
        ValueFormat.U8 => (ulong.MinValue, ulong.MaxValue),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not an integer format."),
    };
}
