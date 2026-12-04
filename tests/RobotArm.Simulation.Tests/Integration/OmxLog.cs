using System.Globalization;
using System.Text.Json;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tests.Integration;

// OMX-TRP (test raporu) için ölçülen değerler. Her OMX testi ölçtüğünü, denetimden ÖNCE, bin/.../omx/<kod>.txt dosyasına
// yazar; böylece kalan bir testin ölçülen değeri de rapora girer. Rapor bu dosyalardan ve trx sonucundan derlenir.
internal static class OmxLog
{
    public static string Folder => Path.Combine(AppContext.BaseDirectory, "omx");

    public static void Write(string code, params string[] lines)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllLines(Path.Combine(Folder, code + ".txt"), lines);
    }

    // Koşunun CSV'si (OMX.F.18 biçimi); kalan testin hata kaydına eklenir.
    public static string SaveCsv(string name, LabSession s)
    {
        string dir = Path.Combine(Folder, "csv");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, name + ".csv");
        s.SaveCsv(path);
        return path;
    }

    public static string F(double v, string format = "G6") => v.ToString(format, CultureInfo.InvariantCulture);

    public static string E(double v) => v.ToString("0.###E+0", CultureInfo.InvariantCulture);

    public static string V(double[] v, string format = "G6") => "[" + string.Join(", ", v.Select(x => F(x, format))) + "]";
}

// Testlerin ortak kurulumu: belgenin referans yapılandırması (Varsayılana dön + Sıfırla) ve küçük yardımcılar.
internal static class Omx
{
    public static double Deg(double d) => d * Math.PI / 180.0;

    public static double ToDeg(double r) => r * 180.0 / Math.PI;

    public static JsonElement Json(string file) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Integration", file))).RootElement;

    public static double[] Vector(JsonElement e) => e.EnumerateArray().Select(x => x.GetDouble()).ToArray();

    public static double[,] Matrix(JsonElement e)
    {
        double[][] rows = e.EnumerateArray().Select(Vector).ToArray();
        var m = new double[rows.Length, rows[0].Length];
        for (int i = 0; i < rows.Length; i++)
            for (int j = 0; j < rows[i].Length; j++) m[i, j] = rows[i][j];
        return m;
    }

    // max |a − b| / max |b| (b: referans).
    public static double RelativeError(double[] expected, double[] actual)
    {
        double scale = expected.Max(Math.Abs), err = 0.0;
        for (int i = 0; i < expected.Length; i++) err = Math.Max(err, Math.Abs(expected[i] - actual[i]));
        return err / Math.Max(scale, 1e-300);
    }

    public static double[] Flat(double[,] m) => m.Cast<double>().ToArray();

    // Referans yapılandırma: LabSession'ın varsayılanları (Dünya, yük 0, RK4, h = 0,5 ms, tork 0, q0 = 0, 10 s).
    public static LabSession Session(Action<LabSession>? setup = null)
    {
        var s = new LabSession();
        setup?.Invoke(s);
        return s;
    }

    // Formun zamanlayıcısı gibi koşuyu sonuna dek ilerletir (10 ms'lik dilimler; motorun kare aralığı).
    public static LabSession RunToEnd(LabSession s, double tickS = 0.01)
    {
        int guard = 0;
        while (s.CanContinue && guard++ < 1_000_000) s.Advance(tickS);
        return s;
    }

    public static void FrictionOff(LabSession s)
    {
        s.Parameters.ViscousFrictionNmsPerRad = 0.0;
        s.Parameters.CoulombFrictionNm = 0.0;
    }

    // Kapalı çevrim, belgenin S7'si: q0 = 0'dan (0,5; −0,2; 0,2; 0,8) rad'a 2 s'lik beşinci derece hareket, 10 s.
    public static void S7(LabSession s, ControllerKind controller = ControllerKind.ComputedTorque)
    {
        s.ClosedLoop = true;
        s.Closed = new ClosedLoopSettings { Controller = controller, Task = TaskKind.JointQuintic };
        s.Closed.TargetQRad = [0.5, -0.2, 0.2, 0.8];
        s.Closed.MotionDurationS = 2.0;
        s.DurationS = 10.0;
    }

    // S8: S7 + kodlayıcı (4096 sayım/tur) ve 1 mrad Gauss gürültüsü.
    public static void S8(LabSession s, int seed = 1)
    {
        S7(s);
        s.Closed.Sensor = SensorKind.Encoder;
        s.Closed.EncoderCounts = 4096;
        s.Closed.NoiseStdDevRad = 0.001;
        s.Closed.NoiseSeed = seed;
    }

    public static double MaxJointError(IEnumerable<SimulationSample> history) =>
        history.Where(x => x.QRef != null).Max(x => Enumerable.Range(0, 4).Max(i => Math.Abs(x.QRef[i] - x.Q[i])));

    public static GravityEnvironment Planet(string name) => name switch
    {
        "Earth" => GravityEnvironment.Earth(),
        "Mars" => GravityEnvironment.Mars(),
        "Moon" => GravityEnvironment.Moon(),
        _ => GravityEnvironment.Orbit(),
    };
}
