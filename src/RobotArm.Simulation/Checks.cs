#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace RobotArm.Simulation;

// Problems() denetimlerinin ortak parçaları. Her mesaj "alanAdı: Türkçe açıklama" biçimindedir; alan adı JSON'daki
// addır (camelCase, iç içe alanlarda noktayla).
internal static class Checks
{
    public static void Positive(List<string> problems, string field, double value, double max)
    {
        if (!(double.IsFinite(value) && value > 0.0 && value <= max))
            problems.Add($"{field}: 0'dan büyük ve en çok {Text(max)} olmalıdır (şu an {Text(value)}).");
    }

    public static void InRange(List<string> problems, string field, double value, double min, double max)
    {
        if (!(double.IsFinite(value) && value >= min && value <= max))
            problems.Add($"{field}: {Text(min)} ile {Text(max)} arasında olmalıdır (şu an {Text(value)}).");
    }

    public static void NotNegative(List<string> problems, string field, double value)
    {
        if (!(double.IsFinite(value) && value >= 0.0))
            problems.Add($"{field}: negatif olmayan bir sayı olmalıdır (şu an {Text(value)}).");
    }

    public static void PositiveFinite(List<string> problems, string field, double value)
    {
        if (!(double.IsFinite(value) && value > 0.0))
            problems.Add($"{field}: 0'dan büyük bir sayı olmalıdır (şu an {Text(value)}).");
    }

    public static bool Known<T>(List<string> problems, string field, T value) where T : struct, Enum
    {
        if (Enum.IsDefined(value)) return true;
        problems.Add($"{field}: bilinmeyen değer ({value}).");
        return false;
    }

    // Tam 4 sonlu ve negatif olmayan sayı.
    public static void Gains(List<string> problems, string field, double[]? values)
    {
        if (!Finite(problems, field, values, 4)) return;
        for (int i = 0; i < 4; i++)
            if (values![i] < 0.0) problems.Add($"{field}[{i}]: negatif olamaz (şu an {Text(values[i])}).");
    }

    // Tam 4 sonlu ve eklem sınırlarının içinde açı.
    public static void JointAngles(List<string> problems, string field, double[]? values)
    {
        if (!Finite(problems, field, values, 4)) return;
        for (int i = 0; i < 4; i++)
            InRange(problems, $"{field}[{i}]", values![i], RobotArmLimits.LowerLimitRad(i), RobotArmLimits.UpperLimitRad(i));
    }

    // Tam "count" sonlu sayı.
    public static bool Finite(List<string> problems, string field, double[]? values, int count)
    {
        if (values is null || values.Length != count)
        {
            problems.Add($"{field}: tam {count} sayı içermelidir.");
            return false;
        }
        bool ok = true;
        for (int i = 0; i < count; i++)
        {
            if (double.IsFinite(values[i])) continue;
            problems.Add($"{field}[{i}]: sonlu bir sayı olmalıdır.");
            ok = false;
        }
        return ok;
    }

    public static bool IsWholeMultiple(double value, double step)
    {
        double ratio = value / step;
        return ratio >= 1.0 - 1e-6 && Math.Abs(ratio - Math.Round(ratio)) < 1e-6;
    }

    public static string Text(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
