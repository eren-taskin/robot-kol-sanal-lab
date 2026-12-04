using System.Collections.Generic;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Hazır sunum senaryosu: laboratuvarın en öğretici deneyleri, anlatım sırasıyla. Her adım kendi başına koşar; adım
/// bitince sunum bir sonrakine geçer. Açıklamalar sunumda ekrana yazılır (kısa, ne görüleceğini söyler).
/// </summary>
public static class PresentationScript
{
    /// <summary>Varsayılan sunum: taşıma, yerçekimi, dürtme, basket CT/PID, engel, reçel paketleme, kule, yazı.</summary>
    public static List<PresentationStep> Default()
    {
        List<PresentationStep> list = new List<PresentationStep>();
        AddControlSteps(list);
        AddTaskSteps(list);
        return list;
    }

    // Kontrol dersinin çekirdeği: izleme, yerçekimi ileri beslemesi, bozucu darbe, kontrolcü karşılaştırması.
    private static void AddControlSteps(List<PresentationStep> list)
    {
        list.Add(Step("A→B taşıma", "Kol bloğu A'dan alıp B'ye bırakıyor. Hesaplanmış tork (CT) referansı neredeyse hatasız izliyor; "
            + "takip hatası grafiği sıfıra yapışık.", TaskKind.PickPlace, ControllerKind.ComputedTorque, 1.0));
        PresentationStep gravity = Step("Yerçekimi ileri beslemesi", "PD + yerçekimi kontrolcüsü. 5. saniyede ĝ(q) ileri beslemesi "
            + "kapanıyor: omuz birkaç derece sarkıyor (durum etiketi turuncu). 10. saniyede yeniden açılıyor ve hata sıfıra iniyor.",
            TaskKind.PickPlace, ControllerKind.PdGravity, 1.0);
        gravity.DurationS = 14.0;
        gravity.Events.Add(new PresentationEvent(5.0, PresentationEventKind.GravityOff));
        gravity.Events.Add(new PresentationEvent(10.0, PresentationEventKind.GravityOn));
        list.Add(gravity);
        PresentationStep push = Step("Kola dürtme", "Kol hedefte dururken 4. saniyede uç noktasına 0,1 s'lik bir itme geliyor. "
            + "Kontrolcü itmeyi ölçemez, yalnız hatayı görür ve kolu geri getirir.", TaskKind.JointQuintic, ControllerKind.ComputedTorque, 1.0);
        push.DurationS = 6.5;
        push.Events.Add(new PresentationEvent(4.0, PresentationEventKind.Push));
        list.Add(push);
        list.Add(Step("Basket: CT", "Kafa üstünden atış. Top bırakıldığı anda kolun gerçek uç hızıyla uçuyor. CT savurmayı iyi izliyor: "
            + "basket.", TaskKind.Basketball, ControllerKind.ComputedTorque, 1.0));
        list.Add(Step("Basket: PID", "Aynı atış PID ile. PID savurmada geride kalıyor, top yavaş çıkıyor ve kısa düşüyor.",
            TaskKind.Basketball, ControllerKind.Pid, 1.0));
    }

    // Görevler: çarpışma ve kaçınma, hareketli hedef, hassas yerleştirme, kalemle yazı.
    private static void AddTaskSteps(List<PresentationStep> list)
    {
        PresentationStep straight = Step("Engel: kaçınma kapalı", "Blok düz taşınıyor ve aradaki engele çarpıyor: durum etiketi kırmızı "
            + "(ÇARPIŞMA), çarpışma noktası işaretli.", TaskKind.Obstacle, ControllerKind.ComputedTorque, 1.5);
        straight.AvoidObstacle = false;
        list.Add(straight);
        list.Add(Step("Engel: kaçınma açık", "Kol tutucuyu 45° eğip bloğu engelin üstünden aşırıyor; çarpışma yok.",
            TaskKind.Obstacle, ControllerKind.ComputedTorque, 1.5));
        list.Add(Step("Reçel paketleme", "Dolum makinesinden çıkan dört kavanoz bantta akıyor; kol her birini yakalayıp "
            + "kapağından tutarak koliye düzgünce diziyor.", TaskKind.JamPacking, ControllerKind.ComputedTorque, 2.0));
        list.Add(Step("Kule", "Üç blok sırayla üst üste konuyor; blok alttakinden 12,5 mm'den fazla kayarsa kule devrilir.",
            TaskKind.Stack, ControllerKind.ComputedTorque, 2.0));
        PresentationStep text = Step("Kalemle yazı", "Kol tutucusundaki kalemle kâğıda KON445E yazıyor; her harf ters kinematikle "
            + "çizgi çizgi çiziliyor.", TaskKind.Drawing, ControllerKind.ComputedTorque, 3.0);
        text.Text = "KON445E";
        list.Add(text);
    }

    private static PresentationStep Step(string title, string caption, TaskKind task, ControllerKind controller, double speed)
    {
        PresentationStep s = new PresentationStep();
        s.Title = title;
        s.Caption = caption;
        s.Task = task;
        s.Controller = controller;
        s.Speed = speed;
        return s;
    }
}
