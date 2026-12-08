using System.Reflection;
using System.Text;
using Secs4Net;

namespace SecsGemLab.Tests;

public class ProbeSecs4NetApiTests
{
    [Fact]
    public void Dump()
    {
        var asm = typeof(SecsGem).Assembly;
        var sb = new StringBuilder();
        sb.AppendLine("PROBE-BEGIN " + asm.FullName);
        foreach (var t in asm.GetExportedTypes().OrderBy(t => t.FullName))
        {
            sb.AppendLine($"TYPE {t.FullName} : {t.BaseType?.Name} [{string.Join(",", t.GetInterfaces().Select(i => i.Name))}]");
            if (t.IsEnum)
            {
                sb.AppendLine("  VALUES " + string.Join(", ", Enum.GetNames(t)));
                continue;
            }

            var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var c in t.GetConstructors())
            {
                sb.AppendLine("  CTOR (" + string.Join(", ", c.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}")) + ")");
            }

            foreach (var m in t.GetMembers(flags).Where(m => m.MemberType is MemberTypes.Method or MemberTypes.Property or MemberTypes.Field or MemberTypes.Event))
            {
                if (m is MethodInfo { IsSpecialName: true })
                {
                    continue;
                }

                var text = m switch
                {
                    MethodInfo mi => $"{mi.ReturnType.Name} {mi.Name}<{mi.GetGenericArguments().Length}>({string.Join(", ", mi.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))}){(mi.IsStatic ? " static" : string.Empty)}",
                    PropertyInfo pi => $"prop {pi.PropertyType.Name} {pi.Name}",
                    FieldInfo fi => $"field {fi.FieldType.Name} {fi.Name}",
                    _ => m.Name,
                };
                sb.AppendLine("  " + text);
            }
        }

        sb.AppendLine("PROBE-END");
        throw new InvalidOperationException(sb.ToString());
    }
}
