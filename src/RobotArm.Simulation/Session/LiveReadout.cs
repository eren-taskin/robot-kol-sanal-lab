using System.Collections.Generic;
using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>Durum etiketinin türü: arayüz rengi buna göre seçer.</summary>
public enum StatusKind
{
    /// <summary>Koşu başlamadı veya süre doldu (gri).</summary>
    Idle,

    /// <summary>Koşu sürüyor, her şey olağan (yeşil).</summary>
    Good,

    /// <summary>Koşu sürüyor ama yerçekimi ileri beslemesi kapalı (turuncu).</summary>
    Warn,

    /// <summary>Koşu bir hatayla durdu (kırmızı).</summary>
    Fault,
}

/// <summary>
/// Bir anın canlı okumaları: uç konumu, omuz hatası ve torku, görev aşaması, tutucu, blok ve durum etiketi.
/// <see cref="LabSession.Readout"/> doldurur; arayüz yalnız bu sayıları yazar ve çizer.
/// </summary>
public class LiveReadout
{
    /// <summary>Simülasyon zamanı, s.</summary>
    public double TimeS;

    /// <summary>Uç (takım) noktasının konumu, m.</summary>
    public Point3 Tool;

    /// <summary>Omuz (eklem 2) hatası q_ref − q, rad; açık çevrimde NaN.</summary>
    public double ShoulderErrorRad = double.NaN;

    /// <summary>Omuza uygulanan tork, N·m.</summary>
    public double ShoulderTorqueNm;

    /// <summary>Görev aşamasının adı (ör. "taşıyor").</summary>
    public string Phase = "";

    /// <summary>Bloğun yeri sözle; görevde blok yoksa "blok yok".</summary>
    public string BlockText = "blok yok";

    /// <summary>Tutucunun açıklığı (0 kapalı, 1 açık).</summary>
    public double GripperOpening = 1.0;

    /// <summary>Bloğun ortası (m); görevde blok yoksa null. Taşınırken tutucunun parmakları arasındadır.</summary>
    public Point3 BlockCenter;

    /// <summary>Bloğun düşey eksen etrafındaki dönüşü, rad.</summary>
    public double BlockYawRad;

    /// <summary>Kule görevinde bütün blokların merkezleri, m; diğer görevlerde null.</summary>
    public Point3[] Blocks;

    /// <summary>Basket topunun merkezi (m); basket görevi dışında null.</summary>
    public Point3 BallCenter;

    /// <summary>Basket topu bırakıldı mı.</summary>
    public bool BallReleased;

    /// <summary>Çizim görevinde tutucudaki kalemin ucu ve arka ucu (m); diğer görevlerde null.</summary>
    public Point3 PenTip, PenTail;

    /// <summary>Reçel paketlemede kavanozların alt yüzlerinin ortaları (m; dolum makinesindekiler null); diğer görevlerde null.</summary>
    public Point3[] Jars;

    /// <summary>Basket filesinin ipleri, uç uca nokta çiftleri olarak (filenin o anki şekli); basket yoksa null.</summary>
    public List<Point3> NetLines;

    /// <summary>Şu anki çarpışma ("ön kol ↔ pano") ve yeri; çarpışma yoksa boş metin ve null.</summary>
    public string CollisionText = "";

    /// <summary>Çarpışmanın yeri, m.</summary>
    public Point3 CollisionAt;

    /// <summary>Kola uygulanan itmenin yeri (m) ve kuvveti (N); itme yoksa null.</summary>
    public Point3 PushAt, PushForce;

    /// <summary>Durum etiketinin metni.</summary>
    public string StatusText = "";

    /// <summary>Durum etiketinin türü.</summary>
    public StatusKind Status = StatusKind.Idle;

    /// <summary>Kontrolcülerin durum etiketindeki kısa adları, <see cref="ControllerKind"/> sırasıyla.</summary>
    public static readonly string[] ShortControllerNames = { "PID", "CT", "STSMC", "FF-STSMC", "PD+G", "PS-STSMC" };

    /// <summary>
    /// Plan görevi olmayan görevlerin aşama adı: bekliyor, hedefe gidiyor, hedefte tutuyor, çembere yaklaşıyor,
    /// çember çiziyor. Açık çevrimde "girişler uygulanıyor". Plan görevi seçilmiş ama henüz kurulmamışsa
    /// "başlangıç noktasına gidiyor".
    /// </summary>
    public static string SimplePhase(LabSession s, double t)
    {
        if (!s.ClosedLoop)
            return "girişler uygulanıyor";
        ClosedLoopSettings c = s.Closed;
        if (c.Task == TaskKind.Circle)
            return t < c.CircleApproachS ? "çembere yaklaşıyor" : "çember çiziyor";
        if (c.Task == TaskKind.PickPlace || c.Task == TaskKind.Drawing || c.Task == TaskKind.Basketball || c.Task == TaskKind.BoxDrop
            || c.Task == TaskKind.Obstacle || c.Task == TaskKind.JamPacking || c.Task == TaskKind.Stack
            || c.Task == TaskKind.Door)
            return "başlangıç noktasına gidiyor";   // plan görevi Sıfırla'da kurulur; o zamana dek aşama bilinmez
        if (t < c.StartTimeS)
            return "bekliyor";
        if (c.Task == TaskKind.JointStep || t >= c.StartTimeS + c.MotionDurationS)
            return "hedefte tutuyor";
        return "hedefe gidiyor";
    }

    /// <summary>
    /// Topu ve kalemi yerleştirir. Top varsa nesne kutusu topun durumunu yazar, top bırakıldıktan sonra aşama da
    /// topun durumudur (havada, Basket!, Kaçtı). penFrame doluysa kalem takım ekseni boyunca çizilir: ucu takım
    /// noktasının PenTipBeyondToolM ilerisinde, parmak uçlarının önünde (kalem kâğıttayken kâğıda değer), kuyruğu
    /// takım noktasının 15 cm gerisinde (tutucunun üstünden taşar).
    /// </summary>
    public void PlaceBallAndPen(BasketBall ball, Frame3 penFrame)
    {
        if (penFrame != null)
        {
            PenTip = penFrame.Apply(DrawingPlan.PenTipBeyondToolM, 0.0, 0.0);
            PenTail = penFrame.Apply(-DrawingPlan.PenTailBehindToolM, 0.0, 0.0);
        }
        if (ball == null)
            return;
        BallCenter = ball.Position;
        NetLines = ball.Net.Segments();
        BallReleased = ball.Released;
        BlockText = "top " + ball.Describe();
        if (ball.Released)
            Phase = ball.Describe();
    }

    /// <summary>Kapı açısı θ, rad; kapı görevi yoksa NaN.</summary>
    public double DoorAngleRad = double.NaN;

    /// <summary>Müşterilerin konumları (ayaklarının ortası, m); kapı görevi yoksa boş.</summary>
    public Point3[] Customers = new Point3[0];

    /// <summary>Kontrolcünün yük kestirimi m̂, kg (yük kestiren kontrolcüde; diğerlerinde NaN).</summary>
    public double EstimatedPayloadKg = double.NaN;

    /// <summary>Süper-büküm kazanç ölçeği γ (yük kestiren kontrolcüde; diğerlerinde NaN).</summary>
    public double GainScale = double.NaN;

    /// <summary>Kontrolcünün yükü bilinen gerçek yük (tesisin o anki yükü: ayarlardaki yük ve tutucudaki blok), kg.</summary>
    public double TruePayloadKg;

    /// <summary>Müşterilerin yüzlerinin baktığı yön, rad (x ekseninden); Customers sırasıyla.</summary>
    public double[] CustomerHeadingRad = new double[0];

    /// <summary>Müşteri sandalyesine oturdu mu; Customers sırasıyla.</summary>
    public bool[] CustomerSeated = new bool[0];

    /// <summary>Zil düğmesinin lambası yanıyor mu (basıldı, kapı henüz kapanmaya başlamadı).</summary>
    public bool ButtonLit;

    /// <summary>Kapıyı ve müşterileri yerleştirir; nesne kutusu kapının ve müşterilerin durumunu yazar.</summary>
    public void PlaceDoor(DoorTask door, double t)
    {
        if (door == null)
            return;
        DoorAngleRad = door.Door.AngleRad;
        ButtonLit = door.ButtonLitAt(t);
        int n = door.Customers.Count;
        Customers = new Point3[n];
        CustomerHeadingRad = new double[n];
        CustomerSeated = new bool[n];
        for (int k = 0; k < n; k++)
        {
            Customers[k] = door.Customers.PositionOf(k);
            CustomerHeadingRad[k] = door.Customers.HeadingOf(k);
            CustomerSeated[k] = door.Customers.IsSeated(k);
        }
        BlockText = door.DescribeScene();
    }

    /// <summary>
    /// Kutuya bırakılan bloğu yerleştirir: bırakıldıysa blok fiziğin verdiği yerdedir, nesne kutusu bloğun durumunu
    /// yazar; blok durunca aşama da sonuçtur (kutuda! veya kutunun dışına düştü).
    /// </summary>
    public void PlaceDropped(DroppedBlock block)
    {
        if (block == null || !block.Released)
            return;
        BlockCenter = block.Position;
        BlockText = "blok " + block.Describe();
        if (block.Settled)
            Phase = block.Describe();
    }

    /// <summary>Bloğun konumunu doldurur: taşınırken tutucuda (takım ekseni boyunca), değilse masadaki yerinde.</summary>
    public void PlaceBlock(ITaskStatus status, Frame3 toolFrame, double q1, double t)
    {
        Point3 rest = status == null ? null : status.BlockPositionAt(t);
        if (rest == null)
            return;
        double half = PickPlacePlan.BlockSizeM / 2.0;
        BlockText = status.BlockPlaceAt(t);
        if (status.CarryingAt(t))
        {
            BlockCenter = toolFrame.Apply(PickPlacePlan.LowZM - half, 0.0, 0.0);   // takım x ekseni aşağı bakar
            BlockYawRad = q1;
        }
        else
        {
            BlockCenter = new Point3(rest.X, rest.Y, half);
            BlockYawRad = Math.Atan2(rest.Y, rest.X);
        }
    }
}
