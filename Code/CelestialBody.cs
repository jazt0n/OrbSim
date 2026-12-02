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
        double rotationSpeed = 0.0,
        double orbitEccentricity = 0.0,
        double orbitArgumentOfPeriapsis = 0.0)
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
        OrbitEccentricity = orbitEccentricity;
        OrbitArgumentOfPeriapsis = orbitArgumentOfPeriapsis;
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
    public double OrbitEccentricity { get; }
    public double OrbitArgumentOfPeriapsis { get; }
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

        ComputeEllipticalState(OrbitAngle, out Vec2d relPos, out Vec2d relVel);
        PositionD = OrbitParent.PositionD + relPos;
        VelocityD = OrbitParent.VelocityD + relVel;
    }

    public Vec2d GetPositionAtOffset(double futureTime)
    {
        if (OrbitParent == null)
            return PositionD;

        ComputeEllipticalState(OrbitAngle + OrbitAngularSpeed * futureTime, out Vec2d relPos, out _);
        return OrbitParent.GetPositionAtOffset(futureTime) + relPos;
    }

    public Vec2d GetVelocityAtOffset(double futureTime)
    {
        if (OrbitParent == null)
            return VelocityD;

        ComputeEllipticalState(OrbitAngle + OrbitAngularSpeed * futureTime, out _, out Vec2d relVel);
        return OrbitParent.GetVelocityAtOffset(futureTime) + relVel;
    }

    public Vector2 GetOrbitPointAtEccentricAnomaly(double eccentricAnomaly)
    {
        if (OrbitParent == null)
            return Position;

        double cosE = Math.Cos(eccentricAnomaly);
        double sinE = Math.Sin(eccentricAnomaly);
        double bScale = Math.Sqrt(Math.Max(0.0, 1.0 - OrbitEccentricity * OrbitEccentricity));
        double xp = OrbitRadius * (cosE - OrbitEccentricity);
        double yp = OrbitRadius * bScale * sinE;
        double cosW = Math.Cos(OrbitArgumentOfPeriapsis);
        double sinW = Math.Sin(OrbitArgumentOfPeriapsis);
        return OrbitParent.Position + new Vector2((float)(xp * cosW - yp * sinW), (float)(xp * sinW + yp * cosW));
    }

    private void ComputeEllipticalState(double meanAnomaly, out Vec2d relPos, out Vec2d relVel)
    {
        if (OrbitEccentricity <= 1e-8)
        {
            double angle = meanAnomaly + OrbitArgumentOfPeriapsis;
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            relPos = new Vec2d(cos * OrbitRadius, sin * OrbitRadius);
            relVel = new Vec2d(-sin * OrbitRadius * OrbitAngularSpeed, cos * OrbitRadius * OrbitAngularSpeed);
            return;
        }

        double e = OrbitEccentricity;
        double m = meanAnomaly % (Math.PI * 2.0);
        if (m < -Math.PI) m += Math.PI * 2.0;
        if (m > Math.PI) m -= Math.PI * 2.0;

        double ea = m + e * Math.Sin(m);
        for (int iter = 0; iter < 6; iter++)
        {
            double f = ea - e * Math.Sin(ea) - m;
            double fp = 1.0 - e * Math.Cos(ea);
            ea -= f / fp;
        }

        double cosE = Math.Cos(ea);
        double sinE = Math.Sin(ea);
        double sqrt1MinusE2 = Math.Sqrt(Math.Max(0.0, 1.0 - e * e));
        double xp = OrbitRadius * (cosE - e);
        double yp = OrbitRadius * sqrt1MinusE2 * sinE;

        double r = OrbitRadius * (1.0 - e * cosE);
        double velFactor = (OrbitAngularSpeed * OrbitRadius * OrbitRadius) / Math.Max(1e-6, r);
        double vxp = -velFactor * sinE;
        double vyp = velFactor * sqrt1MinusE2 * cosE;

        double cosW = Math.Cos(OrbitArgumentOfPeriapsis);
        double sinW = Math.Sin(OrbitArgumentOfPeriapsis);
        relPos = new Vec2d(xp * cosW - yp * sinW, xp * sinW + yp * cosW);
        relVel = new Vec2d(vxp * cosW - vyp * sinW, vxp * sinW + vyp * cosW);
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
        double rSq = offset.LengthSquared();
        if (rSq < 1e-6)
            return ComputeOrbitalAcceleration(body.OrbitParent);

        double a = body.OrbitRadius;
        double invR3 = 1.0 / (rSq * Math.Sqrt(rSq));
        double scale = body.OrbitAngularSpeed * body.OrbitAngularSpeed * (a * a * a) * invR3;
        return ComputeOrbitalAcceleration(body.OrbitParent) - offset * scale;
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
        double rotationSpeed = 0.0,
        double orbitEccentricity = 0.0,
        double orbitArgumentOfPeriapsis = 0.0)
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
            rotationSpeed: rotationSpeed,
            orbitEccentricity: orbitEccentricity,
            orbitArgumentOfPeriapsis: orbitArgumentOfPeriapsis)
    {
    }

    public override bool UsesMonocolorGround => false;
}
