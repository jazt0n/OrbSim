using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace OrbSim;

internal enum AttitudeHoldMode
{
    None,
    Prograde,
    Retrograde
}

internal sealed class ShipController
{
    public SpriteAsset Sprite { get; private set; }
    public float BottomOffset { get; private set; }

    public Vec2d PositionD { get; set; }
    public Vec2d VelocityD { get; set; }
    public Vector2 Position => PositionD.ToVector2();
    public Vector2 Velocity => VelocityD.ToVector2();

    public float Rotation { get; set; }
    public float Fuel { get; set; } = SimConstants.MaxFuel;
    public float Heat { get; set; }
    public bool IsHeating { get; private set; }
    public bool IsThrusting { get; set; }
    public float ThrustThrottle { get; set; } = 1f;
    public bool IsAutoCircularizing { get; set; }
    public AttitudeHoldMode AttitudeHold { get; set; } = AttitudeHoldMode.None;
    public int AutopilotTurnSign { get; private set; }

    public CelestialBody LandedBody { get; private set; }
    public Vec2d LandedLocalOffset { get; private set; }
    private double _landedLocalAngle;
    private float _landedRelativeRotation;
    public CelestialBody GroundColorBody { get; private set; }
    public Color LandingSpotColor { get; private set; } = Color.ForestGreen;

    public void Initialize(SpriteAsset shipSprite)
    {
        Sprite = shipSprite;
        BottomOffset = (shipSprite.OpaqueMaxY - shipSprite.Origin.Y) * shipSprite.WorldScale;
    }

    public void Reset(CelestialBody earth)
    {
        double startAngle = 25.0 * Math.PI / 180.0;
        Vec2d startNormal = new(Math.Cos(startAngle), Math.Sin(startAngle));

        Rotation = (float)Math.Atan2(startNormal.X, -startNormal.Y);
        LockToLandedBody(earth, startNormal);
        PositionD = earth.PositionD + LandedLocalOffset;
        VelocityD = earth.VelocityD;
        Fuel = SimConstants.MaxFuel;
        Heat = 0f;
        IsHeating = false;
        IsThrusting = false;
        ThrustThrottle = 1f;
        IsAutoCircularizing = false;
        AutopilotTurnSign = 0;
        AttitudeHold = AttitudeHoldMode.None;

        GroundColorBody = earth;
        LandingSpotColor = CelestialBody.SampleSurfaceColor(earth, earth, startNormal.ToVector2());
    }

    public float GetAltitude(CelestialBody body) => GetAltitude(PositionD, body);

    public float GetAltitude(Vec2d pos, CelestialBody body) =>
        (float)Math.Max(0.0, (pos - body.PositionD).Length() - body.Radius - BottomOffset);

    public CelestialBody GetFocusBody(IReadOnlyList<CelestialBody> bodies, CelestialBody sun) =>
        LandedBody ?? CelestialBody.GetPrimaryBody(bodies, sun, PositionD);

    public bool CanRotate(IReadOnlyList<CelestialBody> bodies, CelestialBody sun)
    {
        if (LandedBody != null)
            return false;

        var primary = CelestialBody.GetPrimaryBody(bodies, sun, PositionD);
        return GetAltitude(PositionD, primary) > 0.05f;
    }

    private void LockToLandedBody(CelestialBody body, Vec2d normal)
    {
        LandedBody = body;
        _landedLocalAngle = Math.Atan2(normal.Y, normal.X) - body.RotationAngle;
        _landedRelativeRotation = SimConstants.WrapAngle(Rotation - (float)body.RotationAngle);
        LandedLocalOffset = normal * (body.Radius + BottomOffset);
    }

    public void UpdateAttitudeHold(float dt, IReadOnlyList<CelestialBody> bodies, CelestialBody sun)
    {
        AutopilotTurnSign = 0;
        if (AttitudeHold == AttitudeHoldMode.None || !CanRotate(bodies, sun))
            return;

        var primary = CelestialBody.GetPrimaryBody(bodies, sun, PositionD);
        Vec2d relVel = VelocityD - primary.VelocityD;
        if (relVel.LengthSquared() < 1e-4)
            return;

        Vec2d targetDir = AttitudeHold == AttitudeHoldMode.Prograde ? relVel : -relVel;
        float targetAngle = (float)Math.Atan2(targetDir.X, -targetDir.Y);
        float angleErr = SimConstants.WrapAngle(targetAngle - Rotation);
        float maxStep = SimConstants.ShipTurnSpeed * dt;

        if (MathF.Abs(angleErr) <= maxStep)
        {
            Rotation = targetAngle;
        }
        else
        {
            int sign = MathF.Sign(angleErr);
            Rotation += sign * maxStep;
            AutopilotTurnSign = sign;
        }
    }

    public void UpdateAutoCircularize(float dt, IReadOnlyList<CelestialBody> bodies, CelestialBody sun)
    {
        AutopilotTurnSign = 0;
        if (LandedBody != null || Fuel <= 0f)
        {
            IsAutoCircularizing = false;
        AutopilotTurnSign = 0;
        AttitudeHold = AttitudeHoldMode.None;
            IsThrusting = false;
            return;
        }

        var primary = CelestialBody.GetPrimaryBody(bodies, sun, PositionD);
        Vec2d relPos = PositionD - primary.PositionD;
        Vec2d relVel = VelocityD - primary.VelocityD;
        double r = relPos.Length();
        if (r < 1.0)
        {
            IsAutoCircularizing = false;
        AutopilotTurnSign = 0;
        AttitudeHold = AttitudeHoldMode.None;
            IsThrusting = false;
            return;
        }

        Vec2d radialOut = relPos / r;
        Vec2d tangent = new(-radialOut.Y, radialOut.X);
        if (Vec2d.Dot(relVel, tangent) < 0.0)
            tangent = -tangent;

        double circularSpeed = Math.Sqrt(primary.Gm / r);
        Vec2d targetVel = tangent * circularSpeed;
        Vec2d dv = targetVel - relVel;
        double dvMag = dv.Length();

        if (dvMag < 0.05)
        {
            IsAutoCircularizing = false;
        AutopilotTurnSign = 0;
            AttitudeHold = AttitudeHoldMode.None;
            IsThrusting = false;
            ThrustThrottle = 1f;
            return;
        }

        float targetAngle = (float)Math.Atan2(dv.X, -dv.Y);
        float angleErr = SimConstants.WrapAngle(targetAngle - Rotation);
        float maxStep = SimConstants.ShipTurnSpeed * dt;

        if (MathF.Abs(angleErr) <= maxStep)
        {
            Rotation = targetAngle;
        }
        else
        {
            int sign = MathF.Sign(angleErr);
            Rotation += sign * maxStep;
            AutopilotTurnSign = sign;
        }

        if (MathF.Abs(angleErr) < 0.03f)
        {
            IsThrusting = true;
            ThrustThrottle = (float)Math.Clamp(dvMag / 25.0, 0.015, 1.0);
        }
        else
        {
            IsThrusting = false;
        }
    }

    public void StepPhysics(
        double dt,
        SolarSystemSetup world,
        Action<CelestialBody, Vector2, string> onExplosion,
        Action<string> onEjected)
    {
        Vec2d forward = new(Math.Sin(Rotation), -Math.Cos(Rotation));

        if (LandedBody != null)
        {
            bool activeThrust = IsThrusting && Fuel > 0f;
            double throttle = activeThrust ? ThrustThrottle : 0.0;
            Vec2d thrustAccel = activeThrust ? forward * (SimConstants.ShipThrust * throttle) : Vec2d.Zero;
            Vec2d landedPos = LandedBody.PositionD + LandedLocalOffset;
            Vec2d relLanded = landedPos - LandedBody.PositionD;
            double rLanded = relLanded.Length();
            Vec2d gravAtPad = rLanded > 1.0 ? -relLanded * (LandedBody.Gm / (rLanded * rLanded * rLanded)) : Vec2d.Zero;
            Vec2d accelAtPad = gravAtPad + thrustAccel;

            if (!activeThrust && !CanLiftOffFromSurface(relLanded, accelAtPad))
            {
                CelestialBody.AdvanceAll(world.Bodies, dt);
                double worldAngle = _landedLocalAngle + LandedBody.RotationAngle;
                LandedLocalOffset = new Vec2d(Math.Cos(worldAngle), Math.Sin(worldAngle)) * (LandedBody.Radius + BottomOffset);
                PositionD = LandedBody.PositionD + LandedLocalOffset;
                VelocityD = LandedBody.VelocityD;
                Rotation = SimConstants.WrapAngle(_landedRelativeRotation + (float)LandedBody.RotationAngle);
                return;
            }
        }

        int substeps = Math.Clamp((int)Math.Ceiling(dt / SimConstants.MaxPhysicsStep), 1, 120);
        double subDt = dt / substeps;

        for (int i = 0; i < substeps; i++)
        {
            bool activeThrust = IsThrusting && Fuel > 0f;
            double throttle = activeThrust ? ThrustThrottle : 0.0;
            Vec2d thrustAccel = activeThrust ? forward * (SimConstants.ShipThrust * throttle) : Vec2d.Zero;

            if (activeThrust)
            {
                Fuel = (float)Math.Max(0.0, Fuel - SimConstants.FuelBurnRate * throttle * subDt);
                if (Fuel <= 0f)
                {
                    IsThrusting = false;
                    IsAutoCircularizing = false;
        AutopilotTurnSign = 0;
        AttitudeHold = AttitudeHoldMode.None;
                }
            }

            var primary = CelestialBody.GetPrimaryBody(world.Bodies, world.Sun, PositionD);

            if (LandedBody != null)
            {
                Vec2d landedPos = LandedBody.PositionD + LandedLocalOffset;
                Vec2d relLanded = landedPos - LandedBody.PositionD;
                double rLanded = relLanded.Length();
                Vec2d gravAtPad = rLanded > 1.0 ? -relLanded * (LandedBody.Gm / (rLanded * rLanded * rLanded)) : Vec2d.Zero;
                Vec2d accelAtPad = gravAtPad + thrustAccel;

                if (!CanLiftOffFromSurface(relLanded, accelAtPad))
                {
                    CelestialBody.AdvanceAll(world.Bodies, subDt);
                    double worldAngle = _landedLocalAngle + LandedBody.RotationAngle;
                    LandedLocalOffset = new Vec2d(Math.Cos(worldAngle), Math.Sin(worldAngle)) * (LandedBody.Radius + BottomOffset);
                    PositionD = LandedBody.PositionD + LandedLocalOffset;
                    VelocityD = LandedBody.VelocityD;
                    Rotation = SimConstants.WrapAngle(_landedRelativeRotation + (float)LandedBody.RotationAngle);
                    continue;
                }

                Vec2d surfaceVel = new(-LandedBody.RotationSpeed * LandedLocalOffset.Y, LandedBody.RotationSpeed * LandedLocalOffset.X);
                PositionD = landedPos;
                VelocityD = LandedBody.VelocityD + surfaceVel;
                LandedBody = null;
                primary = CelestialBody.GetPrimaryBody(world.Bodies, world.Sun, PositionD);
            }

            // Patched-conic integration inside the primary body's SOI eliminates tidal perturbations
            // from distant bodies (e.g. Earth/Sun destabilizing circular Moon orbits).
            Vec2d relPos = PositionD - primary.PositionD;
            Vec2d relVel = VelocityD - primary.VelocityD;

            Vec2d accelStart = ComputeSingleBodyGravity(primary, relPos) +
                               ComputeRelativeAtmosphericDrag(relPos, relVel, primary) +
                               thrustAccel;

            Vec2d nextRelPos = relPos + relVel * subDt + 0.5 * accelStart * (subDt * subDt);
            Vec2d velPred = relVel + accelStart * subDt;

            CelestialBody.AdvanceAll(world.Bodies, subDt);

            Vec2d accelEnd = ComputeSingleBodyGravity(primary, nextRelPos) +
                             ComputeRelativeAtmosphericDrag(nextRelPos, velPred, primary) +
                             thrustAccel;
            Vec2d nextRelVel = relVel + 0.5 * (accelStart + accelEnd) * subDt;

            PositionD = primary.PositionD + nextRelPos;
            VelocityD = primary.VelocityD + nextRelVel;

            for (int b = 0; b < world.Bodies.Count; b++)
            {
                if (ResolveSurfaceCollision(world.Bodies[b], world.Earth, onExplosion))
                    return;
            }

            if (UpdateHeat(subDt, world, onExplosion))
                return;

            if (CheckSolarSystemEjection(world, onEjected))
                return;
        }
    }

    public void UpdateGroundColorTracking(SolarSystemSetup world)
    {
        if (LandedBody != null)
        {
            GroundColorBody = LandedBody;
            LandingSpotColor = CelestialBody.SampleSurfaceColor(LandedBody, world.Earth, LandedLocalOffset.Normalized().ToVector2());
            return;
        }

        var primary = CelestialBody.GetPrimaryBody(world.Bodies, world.Sun, PositionD);
        float alt = GetAltitude(primary);
        if (GroundColorBody != primary && alt < primary.FadeEndAltitude)
        {
            GroundColorBody = primary;
            Vec2d offset = PositionD - primary.PositionD;
            if (offset.LengthSquared() > 1e-4)
                LandingSpotColor = CelestialBody.SampleSurfaceColor(primary, world.Earth, offset.Normalized().ToVector2());
        }
    }

    public float GetGroundBlend(CelestialBody body, bool isMapMode)
    {
        if (isMapMode || GroundColorBody != body || !body.UsesMonocolorGround)
            return 0f;

        float altitude = GetAltitude(body);
        if (altitude >= body.FadeEndAltitude)
            return 0f;

        float t = Math.Clamp(altitude / body.FadeEndAltitude, 0f, 1f);
        return MathF.Pow(1f - t, 3.0f);
    }

    public (float Factor, Color SkyColor) GetSurfaceTintInfo(SolarSystemSetup world, bool isMapMode)
    {
        var primary = GetFocusBody(world.Bodies, world.Sun);
        if (isMapMode || primary.AtmosphereThickness <= 0f)
            return (0f, primary.AtmosphereSkyColor);

        float altitude = GetAltitude(primary);
        if (altitude >= primary.AtmosphereThickness)
            return (0f, primary.AtmosphereSkyColor);

        float proximity = 1f - Math.Clamp(altitude / primary.AtmosphereThickness, 0f, 1f);
        float factor = MathF.Pow(proximity, 1.4f) * primary.AtmosphereDensityScale;
        return (factor, primary.AtmosphereSkyColor);
    }

    private static Vec2d ComputeSingleBodyGravity(CelestialBody body, Vec2d relPos)
    {
        double distSq = relPos.LengthSquared();
        if (distSq <= 1.0)
            return Vec2d.Zero;

        double dist = Math.Sqrt(distSq);
        return -relPos * (body.Gm / (distSq * dist));
    }

    private Vec2d ComputeRelativeAtmosphericDrag(Vec2d relPos, Vec2d relVel, CelestialBody primary)
    {
        if (primary.AtmosphereThickness <= 0f)
            return Vec2d.Zero;

        float altitude = (float)Math.Max(0.0, relPos.Length() - primary.Radius - BottomOffset);
        float density = CelestialBody.GetAtmosphereDensity(primary, altitude);
        if (density <= 0f)
            return Vec2d.Zero;

        double speed = relVel.Length();
        if (speed <= SimConstants.DragThresholdSpeed)
            return Vec2d.Zero;

        double excessSpeed = speed - SimConstants.DragThresholdSpeed;
        double dragMag = SimConstants.AtmoDragCoeff * density * speed * excessSpeed;
        return -(relVel / speed) * dragMag;
    }

    private bool CanLiftOffFromSurface(Vec2d offsetFromBody, Vec2d netRelativeAccel)
    {
        if (!IsThrusting || offsetFromBody.LengthSquared() < 1e-6)
            return false;

        Vec2d radialOut = offsetFromBody.Normalized();
        return Vec2d.Dot(netRelativeAccel, radialOut) > 0.0;
    }

    private bool ResolveSurfaceCollision(
        CelestialBody body,
        CelestialBody earth,
        Action<CelestialBody, Vector2, string> onExplosion)
    {
        Vec2d offset = PositionD - body.PositionD;
        double dist = offset.Length();
        double contactDist = body.Radius + BottomOffset;

        if (dist > contactDist || dist < 1e-5)
            return false;

        Vec2d normal = offset / dist;
        PositionD = body.PositionD + normal * contactDist;

        if (body.ExplodeOnContact)
        {
            onExplosion(body, normal.ToVector2(), $"DESTROYED IN {body.Name.ToUpperInvariant()}");
            return true;
        }

        Vec2d surfaceVel = new(-body.RotationSpeed * offset.Y, body.RotationSpeed * offset.X);
        Vec2d relVel = VelocityD - (body.VelocityD + surfaceVel);
        double radialSpeed = Vec2d.Dot(relVel, normal);
        if (radialSpeed < 0.0)
        {
            double impactSpeed = relVel.Length();
            if (impactSpeed > SimConstants.CrashImpactSpeed)
            {
                onExplosion(body, normal.ToVector2(), $"IMPACT ON {body.Name.ToUpperInvariant()} AT {impactSpeed:0} m/s");
                return true;
            }

            // Land gently: cancel inward velocity and damp tangential surface sliding.
            Vec2d tangential = relVel - normal * radialSpeed;
            Vec2d dampedRelVel = tangential * 0.85;
            VelocityD = body.VelocityD + surfaceVel + dampedRelVel;

            if (dampedRelVel.LengthSquared() < 25.0 && !IsThrusting)
            {
                VelocityD = body.VelocityD;
                IsAutoCircularizing = false;
        AutopilotTurnSign = 0;
                AttitudeHold = AttitudeHoldMode.None;
                LockToLandedBody(body, normal);
                GroundColorBody = body;
                LandingSpotColor = CelestialBody.SampleSurfaceColor(body, earth, normal.ToVector2());
            }
        }

        return false;
    }

    private bool UpdateHeat(double subDt, SolarSystemSetup world, Action<CelestialBody, Vector2, string> onExplosion)
    {
        double solarHeatRate = 0.0;
        double sunDist = (PositionD - world.Sun.PositionD).Length();
        if (sunDist < SimConstants.SolarHeatStartRadius)
        {
            double prox = Math.Clamp(
                (SimConstants.SolarHeatStartRadius - sunDist) / (SimConstants.SolarHeatStartRadius - SimConstants.SunRadius),
                0.0,
                1.0);
            solarHeatRate = SimConstants.MaxSolarHeatRate * prox * prox;
        }

        double atmoHeatRate = 0.0;
        var primaryBody = GetFocusBody(world.Bodies, world.Sun);
        if (primaryBody.AtmosphereThickness > 0f)
        {
            float altitude = GetAltitude(primaryBody);
            float density = CelestialBody.GetAtmosphereDensity(primaryBody, altitude);
            if (density > 0f)
            {
                double airspeed = (VelocityD - primaryBody.VelocityD).Length();
                if (airspeed > SimConstants.ReentryFlameSpeed)
                {
                    double speedFactor = Math.Clamp((airspeed - SimConstants.ReentryFlameSpeed) / 350.0, 0.0, 1.0);
                    atmoHeatRate = SimConstants.MaxAtmoHeatRate * speedFactor * Math.Clamp(density * 3.5, 0.2, 1.0);
                }
            }
        }

        double heatGain = solarHeatRate + atmoHeatRate;
        IsHeating = heatGain > 0.5;

        if (IsHeating)
        {
            Heat = (float)Math.Min(SimConstants.MaxHeat, Heat + heatGain * subDt);
            if (Heat >= SimConstants.MaxHeat)
            {
                var primary = GetFocusBody(world.Bodies, world.Sun);
                Vec2d offset = PositionD - primary.PositionD;
                Vector2 normal = offset.LengthSquared() > 1e-4 ? offset.Normalized().ToVector2() : new Vector2(0f, -1f);
                onExplosion(primary, normal, "SHIP OVERHEATED");
                return true;
            }
        }
        else
        {
            Heat = (float)Math.Max(0.0, Heat - SimConstants.HeatCoolRate * subDt);
        }

        return false;
    }

    private bool CheckSolarSystemEjection(SolarSystemSetup world, Action<string> onEjected)
    {
        if (LandedBody != null)
            return false;

        if (CelestialBody.GetPrimaryBody(world.Bodies, world.Sun, PositionD) != world.Sun)
            return false;

        Vec2d relPos = PositionD - world.Sun.PositionD;
        Vec2d relVel = VelocityD - world.Sun.VelocityD;
        double r = relPos.Length();
        if (r <= SimConstants.PlutoOrbitRadius * 5.52 || Vec2d.Dot(relPos, relVel) <= 0.0)
            return false;

        double solarEnergy = 0.5 * relVel.LengthSquared() - SimConstants.GmSun / r;
        if (solarEnergy >= 0.0 || r > SimConstants.PlutoOrbitRadius * 7.68)
        {
            Vec2d toMystery = world.Mystery.PositionD - PositionD;
            if (Vec2d.Dot(relVel.Normalized(), toMystery.Normalized()) > 0.70 &&
                r <= world.Mystery.PositionD.Length() + world.Mystery.SoiRadius * 2.0)
                return false;

            onEjected("EJECTED FROM SOLAR SYSTEM");
            return true;
        }

        return false;
    }
}
