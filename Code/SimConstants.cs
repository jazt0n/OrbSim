using System;
using Microsoft.Xna.Framework;

namespace OrbSim;

internal readonly record struct Vec2d(double X, double Y)
{
    public static readonly Vec2d Zero = new(0.0, 0.0);

    public double LengthSquared() => X * X + Y * Y;
    public double Length() => Math.Sqrt(X * X + Y * Y);

    public Vec2d Normalized()
    {
        double len = Length();
        return len > 1e-12 ? new Vec2d(X / len, Y / len) : Zero;
    }

    public Vector2 ToVector2() => new((float)X, (float)Y);

    public static double Dot(Vec2d a, Vec2d b) => a.X * b.X + a.Y * b.Y;
    public static Vec2d FromVector2(Vector2 v) => new(v.X, v.Y);

    public static Vec2d operator +(Vec2d a, Vec2d b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2d operator -(Vec2d a, Vec2d b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2d operator -(Vec2d a) => new(-a.X, -a.Y);
    public static Vec2d operator *(Vec2d a, double s) => new(a.X * s, a.Y * s);
    public static Vec2d operator *(double s, Vec2d a) => new(a.X * s, a.Y * s);
    public static Vec2d operator /(Vec2d a, double s) => new(a.X / s, a.Y / s);
}

internal static class SimConstants
{
    public const float EarthRadius = 4000f;
    public const float AtmosphereThickness = 720f;
    public const float AtmosphereRadius = EarthRadius + AtmosphereThickness;
    public const float EarthGroundFadeAltitude = 160f;

    public const float MoonRadius = EarthRadius * 0.25f;
    public const float MoonOrbitRadius = 20400f;
    public const float MoonGroundFadeAltitude = 110f;

    public const float MarsRadius = EarthRadius * 0.55f;
    public const float MarsOrbitRadius = 165000f;
    public const float MarsAtmosphereThickness = 432f;
    public const float MarsAtmosphereRadius = MarsRadius + MarsAtmosphereThickness;
    public const float MarsAtmosphereDensityScale = 0.30f;
    public const float MarsGroundFadeAltitude = 120f;
    public const float DeimosRadius = MoonRadius * 0.22f;
    public const float DeimosOrbitRadius = 9200f;
    public const float DeimosGroundFadeAltitude = 45f;

    public const float VenusRadius = EarthRadius * 0.95f;
    public const float VenusOrbitRadius = 46000f;
    public const float VenusAtmosphereThickness = 1140f;
    public const float VenusAtmosphereRadius = VenusRadius + VenusAtmosphereThickness;
    public const float VenusAtmosphereDensityScale = 2.2f;
    public const float VenusGroundFadeAltitude = 160f;

    public const float JupiterRadius = EarthRadius * 1.85f;
    public const float JupiterOrbitRadius = 290000f;
    public const float JupiterAtmosphereThickness = 1680f;
    public const float JupiterAtmosphereRadius = JupiterRadius + JupiterAtmosphereThickness;
    public const float JupiterAtmosphereDensityScale = 2.8f;
    public const float JupiterMaxSoi = 85000f;
    public const float JupiterGroundFadeAltitude = 300f;

    public const float IoRadius = MoonRadius * 1.05f;
    public const float IoOrbitRadius = 18000f;
    public const float EuropaRadius = MoonRadius * 0.90f;
    public const float EuropaOrbitRadius = 30000f;
    public const float GanymedeRadius = MoonRadius * 1.52f;
    public const float GanymedeOrbitRadius = 48000f;
    public const float CallistoRadius = MoonRadius * 1.39f;
    public const float CallistoOrbitRadius = 71000f;
    public const float GalileanGroundFadeAltitude = 110f;

    public const float PlutoRadius = EarthRadius * 0.16f;
    public const float PlutoOrbitRadius = EarthOrbitRadius * 4f;
    public const float PlutoGroundFadeAltitude = 70f;

    public const float CometRadius = DeimosRadius * 3f;
    public const float CometSemiMajorAxis = 375000f;
    public const double CometEccentricity = 0.825;
    public const double CometArgumentOfPeriapsis = 0.65;
    public const float CometSoi = 18000f;

    public const float MysteryRadius = JupiterRadius;
    public const double MysteryPositionX = -3_357_500.0;
    public const double MysteryPositionY = -1_535_000.0;
    public const float MysterySoi = JupiterMaxSoi;

    public const float SunRadius = 10000f;
    public const float SunCoronaRadius = 13000f;
    public const float SunGroundFadeAltitude = 500f;
    public const float EarthOrbitRadius = 100000f;

    // Gravitational parameters (all bodies scaled by 0.85; Earth surface g = 102 m/s^2)
    private const double GmEarthBase = 816_000_000.0;
    public const double GmEarth = GmEarthBase * 2.0;
    public const double GmMoon = GmEarth * 0.015;
    public const double GmMars = GmEarth * 0.20;
    public const double GmDeimos = GmEarth * 0.0005;
    public const double GmVenus = GmEarth * 0.90;
    public const double GmJupiter = GmEarth * 2.2;
    public const double GmIo = GmEarth * 0.018;
    public const double GmEuropa = GmEarth * 0.010;
    public const double GmGanymede = GmEarth * 0.030;
    public const double GmCallisto = GmEarth * 0.022;
    public const double GmPluto = GmEarth * 0.004;
    public const double GmComet = GmEarth * 0.004;
    public const double GmMystery = GmJupiter * 2.0;
    public const double GmSun = GmEarthBase * 10.0;

    public const float ShipWorldHeight = 13.2f;
    public const float ShipThrust = 144f;
    public const float ShipTurnSpeed = 2.6f;
    public const float MaxFuel = 123.93f;
    public const float FuelBurnRate = 2.4f;
    public const float CrashImpactSpeed = 80f;
    public const float ReentryFlameSpeed = 400f;
    public const double DefaultBodyRotationSpeed = -0.008;

    public const float MaxHeat = 100f;
    public const float HeatCoolRate = 18f;
    public const float SolarHeatStartRadius = SunCoronaRadius * 1.35f;
    public const float MaxSolarHeatRate = 130f;
    public const float MaxAtmoHeatRate = 110f;

    public const float DragThresholdSpeed = 120f;
    public const float AtmoDragCoeff = 0.0072f;

    public const float LandedZoom = 4.8f;
    public const float CloseShipZoom = 5.2f;
    public const float MinFlightZoom = 0.04f;
    public const float SpeedZoomFactor = 0.015f;
    public const float CameraSmoothRate = 7f;

    public const double MaxPhysicsStep = 1.0 / 240.0;
    public const int MaxPredictionSteps = 900;
    public const int GroundCircleSegments = 256;
    public const float FadeDuration = 0.65f;
    public const float MapExitHoldDuration = 0.5f;

    public static float WrapAngle(float angle)
    {
        while (angle > MathF.PI) angle -= MathF.PI * 2f;
        while (angle < -MathF.PI) angle += MathF.PI * 2f;
        return angle;
    }
}
