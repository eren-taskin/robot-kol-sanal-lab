using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>Bir müşterinin durumu.</summary>
public enum CustomerState
{
    /// <summary>Dışarıda, kapının önünde bekliyor.</summary>
    Waiting,

    /// <summary>Kapıdan geçiyor.</summary>
    Walking,

    /// <summary>İçeride, kapı bölgesini geçti.</summary>
    Inside,
}

/// <summary>
/// Zile basan müşteri grubu (1:10 ölçekli figürler). Müşteriler kapının dışında, kapı aralığının ortasından geçen
/// doğrunun üstünde sıra olur. Kapı en az PassAngleRad açıkken sırayla yürümeye başlarlar (aralık SpacingS) ve
/// sabit hızla −y yönünde içeri girerler. Kapı bölgesini geçen müşteri (içeride) masadaki sandalyesine yürür ve
/// masaya dönük oturur (RestaurantLayout). Yürüyen müşteri yolunu bitirir; bekleyen müşteri kapı yeterince açık
/// olmadıkça yürümeye başlamaz. Kol, kapı bölgesinde müşteri kaldıkça kapıyı kapatmaz.
/// </summary>
public class CustomerGroup
{
    /// <summary>Bir grupta en çok kaç müşteri olabilir.</summary>
    public const int MaxCount = 5;

    /// <summary>Yürüme hızı, m/s (maket ölçeğinde; gerçekte ≈ 1 m/s).</summary>
    public const double SpeedMps = 0.10;

    /// <summary>İki müşterinin yürümeye başlaması arasındaki süre, s.</summary>
    public const double SpacingS = 1.0;

    /// <summary>Müşteriler kapı bu açıdan fazla açıksa geçer, rad (70°).</summary>
    public const double PassAngleRad = 70.0 * Math.PI / 180.0;

    /// <summary>Figürün gövde yarıçapı, m.</summary>
    public const double RadiusM = 0.012;

    /// <summary>Yürüme yolunun x'i: kapı aralığının ortası, m.</summary>
    public const double PathX = SwingDoor.HingeX + SwingDoor.WidthM / 2.0;

    /// <summary>Yolun başı (dışarıda, ilk müşterinin bekleme yeri), m.</summary>
    public const double StartY = SwingDoor.HingeY + 0.12;

    /// <summary>Girişteki halının iç ucu, m (çizim için; müşteriler buradan sonra sandalyelerine yürür).</summary>
    public const double EndY = SwingDoor.HingeY - 0.25;

    /// <summary>Bu y'nin altına inen müşteri kapının süpürdüğü bölgeyi geçmiştir, m.</summary>
    public const double ClearY = SwingDoor.HingeY - SwingDoor.WidthM - 0.03;

    private const double QueueGapM = 0.035;   // sıradaki müşteriler arası uzaklık
    private const double InwardRad = -Math.PI / 2.0;   // içeri (−y) bakış yönü

    private double[] x = new double[0];
    private double[] y = new double[0];
    private double[] heading = new double[0];   // yüzün baktığı yön, rad (x ekseninden)
    private int[] leg = new int[0];             // içeride izlenen yolun sıradaki noktası
    private bool[] seated = new bool[0];
    private double[] startS = new double[0];   // her müşterinin yürümeye başladığı an, s (NaN: henüz başlamadı)
    private CustomerState[] state = new CustomerState[0];
    private double lastStartS = double.NaN;

    /// <summary>Gruptaki müşteri sayısı.</summary>
    public int Count { get { return y.Length; } }

    /// <summary>Yeni bir grup kurar: count müşteri kapının dışında sıraya girer (önceki grup silinir).</summary>
    public void Arrive(int count)
    {
        int n = Math.Max(0, Math.Min(MaxCount, count));
        x = new double[n];
        y = new double[n];
        heading = new double[n];
        leg = new int[n];
        seated = new bool[n];
        startS = new double[n];
        state = new CustomerState[n];
        for (int k = 0; k < n; k++)
        {
            x[k] = PathX;
            y[k] = StartY + k * QueueGapM;
            heading[k] = InwardRad;
            startS[k] = double.NaN;
            state[k] = CustomerState.Waiting;
        }
        lastStartS = double.NaN;
    }

    /// <summary>t anına kadar h saniye ilerletir; kapı açısı doorAngleRad'a göre bekleyenler yürümeye başlar.</summary>
    public void Advance(double t, double h, double doorAngleRad)
    {
        for (int k = 0; k < Count; k++)
        {
            if (state[k] == CustomerState.Waiting && CanStart(k, t, doorAngleRad))
            {
                state[k] = CustomerState.Walking;
                startS[k] = t;
                lastStartS = t;
            }
            if (state[k] == CustomerState.Walking)
            {
                y[k] -= SpeedMps * h;
                if (y[k] <= ClearY)
                    state[k] = CustomerState.Inside;   // kapı bölgesini geçti; sandalyesine yürür
            }
            else if (state[k] == CustomerState.Inside && !seated[k])
                FollowRoute(k, SpeedMps * h);
        }
    }

    // İçerideki müşteri sandalyesine giden yolun sıradaki noktasına step kadar yürür; son noktada masaya dönük oturur.
    private void FollowRoute(int k, double step)
    {
        Point3[] route = RestaurantLayout.Route(k);
        double dx = route[leg[k]].X - x[k], dy = route[leg[k]].Y - y[k], d = Math.Sqrt(dx * dx + dy * dy);
        if (d > 1e-9)
            heading[k] = Math.Atan2(dy, dx);
        if (d > step)
        {
            x[k] += dx / d * step;
            y[k] += dy / d * step;
            return;
        }
        x[k] = route[leg[k]].X;
        y[k] = route[leg[k]].Y;
        leg[k]++;
        if (leg[k] == route.Length)
        {
            seated[k] = true;
            heading[k] = RestaurantLayout.SeatFacingRad(k);
        }
    }

    /// <summary>k. müşterinin konumu (ayaklarının ortası, masada; oturuyorsa sandalyenin ortası), m.</summary>
    public Point3 PositionOf(int k)
    {
        return new Point3(x[k], y[k], 0.0);
    }

    /// <summary>k. müşterinin yüzünün baktığı yön, rad (x ekseninden): yürürken gittiği yön, otururken masa.</summary>
    public double HeadingOf(int k)
    {
        return heading[k];
    }

    /// <summary>k. müşteri sandalyesine oturdu mu.</summary>
    public bool IsSeated(int k)
    {
        return seated[k];
    }

    /// <summary>k. müşterinin durumu.</summary>
    public CustomerState StateOf(int k)
    {
        return state[k];
    }

    /// <summary>İçeri giren veya kapı bölgesini geçen müşteri sayısı.</summary>
    public int PassedCount()
    {
        int n = 0;
        for (int k = 0; k < Count; k++)
            if (state[k] == CustomerState.Inside || y[k] < ClearY)
                n++;
        return n;
    }

    /// <summary>Hiç müşteri beklemiyor ve kapı bölgesinde müşteri yok mu (kapı kapatılabilir mi).</summary>
    public bool AllPassed()
    {
        return PassedCount() == Count;
    }

    /// <summary>Kapının süpürdüğü bölgede (kapı aralığı ile ClearY arasında) yürüyen müşteri var mı.</summary>
    public bool AnyInDoorZone()
    {
        for (int k = 0; k < Count; k++)
            if (state[k] == CustomerState.Walking && y[k] < StartY && y[k] >= ClearY)
                return true;
        return false;
    }

    // Müşteri yürümeye başlayabilir mi: kapı yeterince açık ve bir önceki müşteri en az SpacingS önce başladı.
    private bool CanStart(int k, double t, double doorAngleRad)
    {
        if (doorAngleRad < PassAngleRad)
            return false;
        if (k > 0 && state[k - 1] == CustomerState.Waiting)
            return false;
        return double.IsNaN(lastStartS) || t >= lastStartS + SpacingS - 1e-9;
    }
}
