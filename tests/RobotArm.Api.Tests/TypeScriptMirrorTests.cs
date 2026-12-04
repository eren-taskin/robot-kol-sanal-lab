using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using RobotArm.Simulation;

namespace RobotArm.Api.Tests;

/// <summary>
/// WEB.S.7: src/RobotArm.Web/src/types/robotArm.ts, C# kayıtlarını ad ad yansıtır. Adlar, sunucunun gerçekten yazdığı
/// JSON'dan alınır; TypeScript yanlış bir adı çalışırken fark etmez, bu test eder.
/// </summary>
public class TypeScriptMirrorTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    private static readonly string Source = File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(ThisFile())!, "..", "..", "src", "RobotArm.Web", "src", "types", "robotArm.ts"));

    private static string ThisFile([CallerFilePath] string path = "") => path;

    public static TheoryData<Type> Records()
    {
        var data = new TheoryData<Type>();
        foreach (Type t in Reachable(typeof(RobotArmParameters), typeof(RunResult), typeof(PlanInfo)).Where(t => !t.IsEnum)) data.Add(t);
        return data;
    }

    public static TheoryData<Type> Enums()
    {
        var data = new TheoryData<Type>();
        foreach (Type t in Reachable(typeof(RobotArmParameters), typeof(RunResult), typeof(PlanInfo)).Where(t => t.IsEnum)) data.Add(t);
        return data;
    }

    [Theory]
    [MemberData(nameof(Records))]
    public void InterfaceHasExactlyTheJsonNames(Type record)
    {
        Match m = Regex.Match(Source, $@"export interface {record.Name} \{{(.*?)\n\}}", RegexOptions.Singleline);
        Assert.True(m.Success, $"robotArm.ts içinde {record.Name} yok.");
        var typed = Regex.Matches(m.Groups[1].Value, @"^\s+(\w+)\??:", RegexOptions.Multiline).Select(x => x.Groups[1].Value);
        var written = Web.GetTypeInfo(record).Properties.Select(p => p.Name);
        Assert.Equal(written.Order(), typed.Order());
    }

    [Theory]
    [MemberData(nameof(Enums))]
    public void UnionHasEveryEnumValue(Type enumType)
    {
        Match m = Regex.Match(Source, $@"export type {enumType.Name} = ([\d |]+)");
        Assert.True(m.Success, $"robotArm.ts içinde {enumType.Name} yok.");
        var typed = m.Groups[1].Value.Split('|', StringSplitOptions.TrimEntries).Select(int.Parse);
        Assert.Equal(Enum.GetValuesAsUnderlyingType(enumType).Cast<int>(), typed);
    }

    private static HashSet<Type> Reachable(params Type[] roots)
    {
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>(roots);
        while (queue.TryDequeue(out Type? t))
        {
            while (t.IsArray) t = t.GetElementType()!;
            t = Nullable.GetUnderlyingType(t) ?? t;
            if (t.IsGenericType && typeof(IEnumerable).IsAssignableFrom(t)) t = t.GetGenericArguments()[0];
            if (t.Assembly != typeof(RobotArmParameters).Assembly || !seen.Add(t) || t.IsEnum) continue;
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance)) queue.Enqueue(p.PropertyType);
        }
        return seen;
    }
}
