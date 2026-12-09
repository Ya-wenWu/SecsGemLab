using Secs4Net;
using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Hsms.Links;

/// <summary>The only place that translates between Secs4Net items and <see cref="SecsNode"/>.</summary>
internal static class ItemConverter
{
    public static Item ToItem(SecsNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (node.IsList)
        {
            return Item.L(node.Children.Select(ToItem).ToArray());
        }

        return node.Format switch
        {
            ValueFormat.A => Item.A(node.Text),
            ValueFormat.B => Item.B(node.Integers.Select(i => (byte)i).ToArray()),
            ValueFormat.Boolean => Item.Boolean(node.Integers.Select(i => i != 0).ToArray()),
            ValueFormat.I1 => Item.I1(node.Integers.Select(i => (sbyte)i).ToArray()),
            ValueFormat.I2 => Item.I2(node.Integers.Select(i => (short)i).ToArray()),
            ValueFormat.I4 => Item.I4(node.Integers.Select(i => (int)i).ToArray()),
            ValueFormat.I8 => Item.I8(node.Integers.Select(i => (long)i).ToArray()),
            ValueFormat.U1 => Item.U1(node.Integers.Select(i => (byte)i).ToArray()),
            ValueFormat.U2 => Item.U2(node.Integers.Select(i => (ushort)i).ToArray()),
            ValueFormat.U4 => Item.U4(node.Integers.Select(i => (uint)i).ToArray()),
            ValueFormat.U8 => Item.U8(node.Integers.Select(i => (ulong)i).ToArray()),
            ValueFormat.F4 => Item.F4(node.Floats.Select(f => (float)f).ToArray()),
            ValueFormat.F8 => Item.F8(node.Floats.ToArray()),
            _ => throw new ArgumentOutOfRangeException(nameof(node), node.Format, "Unsupported format."),
        };
    }

    public static SecsNode FromItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.Format switch
        {
            SecsFormat.List => SecsNode.List(item.Items.Select(FromItem).ToArray()),
            SecsFormat.ASCII or SecsFormat.JIS8 => SecsNode.Ascii(item.GetString()),
            SecsFormat.Binary => SecsNode.Binary(item.GetMemory<byte>().ToArray()),
            SecsFormat.Boolean => SecsNode.Bool(item.GetMemory<bool>().ToArray()),
            SecsFormat.I1 => Integers(ValueFormat.I1, item.GetMemory<sbyte>().ToArray().Select(v => (Int128)v)),
            SecsFormat.I2 => Integers(ValueFormat.I2, item.GetMemory<short>().ToArray().Select(v => (Int128)v)),
            SecsFormat.I4 => Integers(ValueFormat.I4, item.GetMemory<int>().ToArray().Select(v => (Int128)v)),
            SecsFormat.I8 => Integers(ValueFormat.I8, item.GetMemory<long>().ToArray().Select(v => (Int128)v)),
            SecsFormat.U1 => Integers(ValueFormat.U1, item.GetMemory<byte>().ToArray().Select(v => (Int128)v)),
            SecsFormat.U2 => Integers(ValueFormat.U2, item.GetMemory<ushort>().ToArray().Select(v => (Int128)v)),
            SecsFormat.U4 => Integers(ValueFormat.U4, item.GetMemory<uint>().ToArray().Select(v => (Int128)v)),
            SecsFormat.U8 => Integers(ValueFormat.U8, item.GetMemory<ulong>().ToArray().Select(v => (Int128)v)),
            SecsFormat.F4 => SecsNode.Float(ValueFormat.F4, item.GetMemory<float>().ToArray().Select(v => (double)v).ToArray()),
            SecsFormat.F8 => SecsNode.Float(ValueFormat.F8, item.GetMemory<double>().ToArray()),
            _ => throw new ArgumentOutOfRangeException(nameof(item), item.Format, "Unsupported SECS-II format."),
        };
    }

    private static SecsNode Integers(ValueFormat format, IEnumerable<Int128> values) =>
        SecsNode.Integer(format, values.ToArray());
}
