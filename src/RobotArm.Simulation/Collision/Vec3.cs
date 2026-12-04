using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Collision;

/// <summary>Çarpışma hesabı için küçük 3B vektör (m). Point3 sınıfının aksine değer türüdür ve işleçleri vardır.</summary>
public readonly struct Vec3
{
    /// <summary>x bileşeni, m.</summary>
    public readonly double X;

    /// <summary>y bileşeni, m.</summary>
    public readonly double Y;

    /// <summary>z bileşeni, m.</summary>
    public readonly double Z;

    /// <summary>Bileşenlerden kurar.</summary>
    public Vec3(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>Sıfır vektörü.</summary>
    public static readonly Vec3 Zero = new Vec3(0.0, 0.0, 0.0);

    /// <summary>Point3'ten çevirir.</summary>
    public static Vec3 From(Point3 p) { return new Vec3(p.X, p.Y, p.Z); }

    /// <summary>Point3'e çevirir.</summary>
    public Point3 ToPoint() { return new Point3(X, Y, Z); }

    /// <summary>Toplama.</summary>
    public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }

    /// <summary>Çıkarma.</summary>
    public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }

    /// <summary>Ters işaret.</summary>
    public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }

    /// <summary>Sayıyla çarpma.</summary>
    public static Vec3 operator *(Vec3 a, double k) { return new Vec3(a.X * k, a.Y * k, a.Z * k); }

    /// <summary>Sayıyla çarpma.</summary>
    public static Vec3 operator *(double k, Vec3 a) { return new Vec3(a.X * k, a.Y * k, a.Z * k); }

    /// <summary>İç çarpım.</summary>
    public static double Dot(Vec3 a, Vec3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }

    /// <summary>Dış çarpım.</summary>
    public static Vec3 Cross(Vec3 a, Vec3 b)
    {
        return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }

    /// <summary>Uzunluğun karesi, m².</summary>
    public double LengthSquared { get { return X * X + Y * Y + Z * Z; } }

    /// <summary>Uzunluk, m.</summary>
    public double Length { get { return Math.Sqrt(LengthSquared); } }

    /// <summary>Birim vektör; sıfıra çok yakınsa sıfır vektörü.</summary>
    public Vec3 Normalized()
    {
        double l = Length;
        return l < 1e-15 ? Zero : this * (1.0 / l);
    }
}
