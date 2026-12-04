namespace RobotArm.Simulation.Collision;

/// <summary>Sahnedeki bir katının denetimdeki rolü.</summary>
public enum SolidRole
{
    /// <summary>Engel: kol da taşınan nesne de değmemeli (en az açıklık istenir).</summary>
    Obstacle,

    /// <summary>
    /// Taşıyan yüzey (masa, bant, koli tabanı, kutu tabanı, kuledeki blok): taşınan nesne alırken ve bırakırken buna
    /// oturur, bu değme doğaldır. Kol için engel sayılır.
    /// </summary>
    Support,

    /// <summary>Kavranacak nesne (bloğu, kavanozu, kapı tutamağı): tutucu ona yaklaşır; batmamalı ama açıklık istenmez.</summary>
    GraspTarget,
}

/// <summary>Sahnedeki bir katı: adı, şekli ve rolü.</summary>
public class SceneSolid
{
    /// <summary>Katının adı ("koli duvarı", "2. kavanoz" ...).</summary>
    public string Name;

    /// <summary>Şekli, taban çerçevesinde.</summary>
    public ConvexShape Shape;

    /// <summary>Denetimdeki rolü.</summary>
    public SolidRole Role;

    /// <summary>Alanları doldurarak kurar.</summary>
    public SceneSolid(string name, ConvexShape shape, SolidRole role)
    {
        Name = name;
        Shape = shape;
        Role = role;
    }
}
