using System.Collections.Concurrent;

namespace RobotArm.Api.Hubs;

/// <summary>
/// Çalışan koşular, bağlantı kimliğine göre; bir bağlantının en çok bir koşusu vardır. Hub nesnesi tek çağrı yaşar
/// (kılavuz 6.3), bu yüzden koşular hub'ın alanında değil, sunucu boyunca yaşayan bu tekil (singleton) nesnededir.
/// Kılavuzdaki statik sözlükle aynı işi görür; DI'dan geldiği için her test sunucusunun kaydı ayrıdır.
/// </summary>
public sealed class RunRegistry
{
    private readonly ConcurrentDictionary<string, RunSession> _runs = new();

    /// <summary>Çalışan koşu sayısı.</summary>
    public int Count => _runs.Count;

    /// <summary>Bağlantının çalışan koşusu.</summary>
    public bool TryGet(string connectionId, out RunSession session) => _runs.TryGetValue(connectionId, out session!);

    /// <summary>Bağlantının koşusunu kaydeder.</summary>
    public void Add(string connectionId, RunSession session) => _runs[connectionId] = session;

    /// <summary>Bağlantının koşusunu kayıttan çıkarır ve döndürür.</summary>
    public bool TryRemove(string connectionId, out RunSession session) => _runs.TryRemove(connectionId, out session!);

    /// <summary>Kendiliğinden biten koşuyu çıkarır; bu arada yenisi başladıysa ona dokunmaz.</summary>
    public void RemoveIfSame(string connectionId, RunSession session) =>
        _runs.TryRemove(new KeyValuePair<string, RunSession>(connectionId, session));
}
