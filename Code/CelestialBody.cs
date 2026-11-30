using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal readonly record struct SpriteAsset(
    Texture2D Texture,
    Color[] RawPixels,
    Vector2 Origin,
    float WorldScale,
    int OpaqueMaxY);

internal class CelestialBody
{
    public CelestialBody(
        string name,
        float radius,
        double gm,
        float atmosphereThickness,
        float fadeEndAltitude,
        float soiRadius,
        SpriteAsset sprite,
        CelestialBody orbitParent = null,
        double orbitRadius = 0.0,
        double orbitAngularSpeed = 0.0,
        float atmosphereDensityScale = 1f,
        Color? atmosphereSkyColor = null,
        bool explodeOnContact = false,
        double rotationSpeed = 0.0)
    {
        Name = name;
        Radius = radius;
        Gm = gm;
        AtmosphereThickness = atmosphereThickness;
        AtmosphereDensityScale = atmosphereDensityScale;
        AtmosphereSkyColor = atmosphereSkyColor ?? new Color(42, 118, 210);
        ExplodeOnContact = explodeOnContact;
        RotationSpeed = rotationSpeed;
        FadeEndAltitude = fadeEndAltitude;
        SoiRadius = soiRadius;
        Sprite = sprite;
        OrbitParent = orbitParent;
        OrbitRadius = orbitRadius;
        OrbitAngularSpeed = orbitAngularSpeed;
    }

    public string Name { get; }
    public float Radius { get; }
    public double Gm { get; }
    public float AtmosphereThickness { get; }
    public float AtmosphereDensityScale { get; }
    public Color AtmosphereSkyColor { get; }
    public bool ExplodeOnContact { get; }
    public virtual bool UsesMonocolorGround => true;
    public float FadeEndAltitude { get; }
    public float SoiRadius { get; }
    public SpriteAsset Sprite { get; }
    public CelestialBody OrbitParent { get; }
    public double OrbitRadius { get; }
    public double OrbitAngularSpeed { get; }
    public double RotationSpeed { get; }

    public double OrbitAngle { get; set; }
    public double RotationAngle { get; set; }
    public Vec2d PositionD { get; set; }
    public Vec2d VelocityD { get; set; }
    public Vector2 Position => PositionD.ToVector2();
    public Vector2 Velocity => VelocityD.ToVector2();

    public void UpdateOrbitState()
    {
        if (OrbitParent == null)
            return;

        double cos = Math.Cos(OrbitAngle);
        double sin = Math.Sin(OrbitAngle);
        PositionD = OrbitParent.PositionD + new Vec2d(cos * OrbitRadius, sin * OrbitRadius);
        VelocityD = OrbitParent.VelocityD + new Vec2d(
            -sin * OrbitRadius * OrbitAngularSpeed,
             cos * OrbitRadius * OrbitAngularSpeed);
    }

    public Vec2d GetPositionAtOffset(double futureTime)
    {
        if (OrbitParent == null)
            return PositionD;

        double angle = OrbitAngle + OrbitAngularSpeed * futureTime;
        return OrbitParent.GetPositionAtOffset(futureTime) +
               new Vec2d(Math.Cos(angle) * OrbitRadius, Math.Sin(angle) * OrbitRadius);
    }

    public Vec2d GetVelocityAtOffset(double futureTime)
    {
        if (OrbitParent == null)
            return VelocityD;

        double angle = OrbitAngle + OrbitAngularSpeed * futureTime;
        return OrbitParent.GetVelocityAtOffset(futureTime) +
               new Vec2d(-Math.Sin(angle) * OrbitRadius * OrbitAngularSpeed, Math.Cos(angle) * OrbitRadius * OrbitAngularSpeed);
    }

    public static void AdvanceAll(IReadOnlyList<CelestialBody> bodies, double dt)
    {
        for (int i = 0; i < bodies.Count; i++)
        {
            var body = bodies[i];
            if (body.RotationSpeed != 0.0)
                body.RotationAngle += body.RotationSpeed * dt;

            if (body.OrbitParent == null)
                continue;

            body.OrbitAngle += body.OrbitAngularSpeed * dt;
            body.UpdateOrbitState();
        }
    }

    public static Vec2d ComputeOrbitalAcceleration(CelestialBody body)
    {
        if (body.OrbitParent == null)
            return Vec2d.Zero;

        Vec2d offset = body.PositionD - body.OrbitParent.PositionD;
        return ComputeOrbitalAcceleration(body.OrbitParent) -
               offset * (body.OrbitAngularSpeed * body.OrbitAngularSpeed);
    }

    public static Vec2d ComputeGravity(IReadOnlyList<CelestialBody> bodies, Vec2d pos, double futureTime)
    {
        Vec2d accel = Vec2d.Zero;
        for (int i = 0; i < bodies.Count; i++)
        {
            var body = bodies[i];
            Vec2d bodyPos = futureTime == 0.0 ? body.PositionD : body.GetPositionAtOffset(futureTime);
            Vec2d delta = pos - bodyPos;
            double distSq = delta.LengthSquared();
            if (distSq > 1.0)
            {
                double dist = Math.Sqrt(distSq);
                accel -= delta * (body.Gm / (distSq * dist));
            }
        }
        return accel;
    }

    public static CelestialBody GetPrimaryBody(IReadOnlyList<CelestialBody> bodies, CelestialBody rootSun, Vec2d pos)
    {
        CelestialBody best = rootSun;
        for (int i = 0; i < bodies.Count; i++)
        {
            var body = bodies[i];
            if (body == rootSun)
                continue;

            if ((pos - body.PositionD).Length() <= body.SoiRadius && body.SoiRadius < best.SoiRadius)
                best = body;
        }
        return best;
    }

    public static float GetAtmosphereDensity(CelestialBody body, float altitude)
    {
        if (body.AtmosphereThickness <= 0f || altitude >= body.AtmosphereThickness)
            return 0f;

        float t = Math.Clamp(altitude / body.AtmosphereThickness, 0f, 1f);
        float lowAltBoost = 1f + 1.5f * (1f - t) * (1f - t);
        return body.AtmosphereDensityScale * lowAltBoost * MathF.Exp(-3.5f * t) * (1f - t);
    }

    public static Color SampleSurfaceColor(CelestialBody body, CelestialBody earth, Vector2 outwardNormal)
    {
        if (body == earth)
            return new Color(44, 152, 62);

        var sprite = body.Sprite;
        int w = sprite.Texture.Width;
        int h = sprite.Texture.Height;
        float baseRadiusPx = body.Radius / sprite.WorldScale;

        float cos = MathF.Cos(-(float)body.RotationAngle);
        float sin = MathF.Sin(-(float)body.RotationAngle);
        Vector2 localNormal = new(
            outwardNormal.X * cos - outwardNormal.Y * sin,
            outwardNormal.X * sin + outwardNormal.Y * cos);

        for (float factor = 0.90f; factor >= 0.30f; factor -= 0.10f)
        {
            float sampleR = baseRadiusPx * factor;
            int px = Math.Clamp((int)MathF.Round(sprite.Origin.X + localNormal.X * sampleR), 0, w - 1);
            int py = Math.Clamp((int)MathF.Round(sprite.Origin.Y + localNormal.Y * sampleR), 0, h - 1);
            Color c = sprite.RawPixels[py * w + px];
            if (c.A >= 200)
                return new Color(c.R, c.G, c.B, (byte)255);
        }

        return new Color(80, 140, 80);
    }
}

internal sealed class Asteroid : CelestialBody
{
    public Asteroid(
        string name,
        float radius,
        double gm,
        float soiRadius,
        SpriteAsset sprite,
        CelestialBody orbitParent = null,
        double orbitRadius = 0.0,
        double orbitAngularSpeed = 0.0,
        double rotationSpeed = 0.0)
        : base(
            name,
            radius,
            gm,
            atmosphereThickness: 0f,
            fadeEndAltitude: 0f,
            soiRadius: soiRadius,
            sprite: sprite,
            orbitParent: orbitParent,
            orbitRadius: orbitRadius,
            orbitAngularSpeed: orbitAngularSpeed,
            rotationSpeed: rotationSpeed)
    {
    }

    public override bool UsesMonocolorGround => false;
}
