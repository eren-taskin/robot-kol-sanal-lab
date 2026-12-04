using RobotArm.Simulation;

namespace RobotArm.Api.Hubs;

/// <summary>
/// Karede sonlu olmayan sayı (NaN, ±∞) arar. JSON'da NaN yazılamaz (kılavuz 6.1): Program.cs'teki ayar onu "NaN" metni
/// olarak yazdırıp bağlantıyı korur, ama sözleşmeye göre NaN hiç gönderilmemelidir. Bu denetim sunucu günlüğüne uyarı
/// yazdırmak içindir; kareyi değiştirmez.
/// </summary>
public static class FrameChecks
{
    /// <summary>Karede sonlu olmayan bir sayı varsa ilkinin alan adını, yoksa null döndürür.</summary>
    public static string? FirstNonFinite(Frame frame)
    {
        if (!double.IsFinite(frame.TS)) return "tS";
        if (!AllFinite(frame.QRad)) return "qRad";
        if (!AllFinite(frame.QDotRad)) return "qDotRad";
        if (!AllFinite(frame.QRefRad)) return "qRefRad";
        if (!AllFinite(frame.ErrorRad)) return "errorRad";
        if (!Finite(frame.MaxErrorRad)) return "maxErrorRad";
        if (!AllFinite(frame.TauNm)) return "tauNm";
        if (!AllFinite(frame.ToolPosM)) return "toolPosM";
        if (frame.JointPosM is not null && !frame.JointPosM.All(AllFinite)) return "jointPosM";
        if (!double.IsFinite(frame.PayloadKg)) return "payloadKg";
        if (!Finite(frame.EstimatedPayloadKg)) return "estimatedPayloadKg";
        if (!Finite(frame.GainScale)) return "gainScale";
        if (!double.IsFinite(frame.GripperOpening)) return "gripperOpening";
        if (frame.Collision is { } collision && !AllFinite(collision.PosM)) return "collision.posM";
        foreach (SceneObject o in frame.SceneObjects ?? [])
        {
            bool ok = AllFinite(o.PosM) && double.IsFinite(o.YawRad) && double.IsFinite(o.PitchRad) && AllFinite(o.SizeM)
                      && (o.PointsM is null || o.PointsM.All(AllFinite));
            if (!ok) return $"sceneObjects[{o.Id}]";
        }
        return null;
    }

    private static bool Finite(double? value) => value is not { } v || double.IsFinite(v);

    private static bool AllFinite(double[]? values) => values is null || values.All(double.IsFinite);
}
