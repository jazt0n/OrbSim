using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal readonly record struct OrbitTelemetry(
    string Status,
    Color StatusColor,
    string OrbitDetails,
    float Speed,
    float Altitude,
    bool IsStableOrbit = false);

internal sealed class OrbitPredictor
{
    private readonly List<Vector2> _points = new(SimConstants.MaxPredictionSteps + 2);
    private readonly List<Vector2> _postSoiPoints = new(SimConstants.MaxPredictionSteps + 2);
    private bool _impactsBody;
    private CelestialBody _referenceBody;
    private CelestialBody _postSoiReferenceBody;
    private Vector2? _apoapsisRelPos;
    private Vector2? _periapsisRelPos;
    private Vector2? _soiEncounterRelPos;
    private CelestialBody _soiEncounterBody;
    private Vector2? _soiExitRelPos;

    public CelestialBody EncounterBody => _soiEncounterBody;

    public void Clear()
    {
        _points.Clear();
        _postSoiPoints.Clear();
        _postSoiReferenceBody = null;
        _impactsBody = false;
        _apoapsisRelPos = null;
        _periapsisRelPos = null;
        _soiEncounterRelPos = null;
        _soiEncounterBody = null;
        _soiExitRelPos = null;
    }

    public void Update(ShipController ship, SolarSystemSetup world, float dt = 0.016f)
    {
        var primary = ship.GetFocusBody(world.Bodies, world.Sun);
        bool primaryChanged = _referenceBody != primary;
        _referenceBody = primary;

        _points.Clear();
        _postSoiPoints.Clear();
        _postSoiReferenceBody = null;
        _impactsBody = false;
        _soiEncounterRelPos = null;
        _soiEncounterBody = null;
        _soiExitRelPos = null;

        if (ship.LandedBody != null)
        {
            _apoapsisRelPos = null;
            _periapsisRelPos = null;
            return;
        }

        Vec2d relPos = ship.PositionD - primary.PositionD;
        Vec2d relVel = ship.VelocityD - primary.VelocityD;
        double predStep = ComputePredictionStep(relPos, relVel, primary);
        double prevAngle = Math.Atan2(relPos.Y, relPos.X);
        double sweptAngle = 0.0;

        _points.Add(relPos.ToVector2());

        CelestialBody postSoiBody = null;
        Vec2d postSoiRelPos = Vec2d.Zero;
        Vec2d postSoiRelVel = Vec2d.Zero;

        for (int i = 0; i < SimConstants.MaxPredictionSteps; i++)
        {
            double t1 = (i + 1) * predStep;
            Vec2d a0 = ComputeBodyGravity(primary, relPos);
            Vec2d nextRelPos = relPos + relVel * predStep + 0.5 * a0 * (predStep * predStep);
            Vec2d a1 = ComputeBodyGravity(primary, nextRelPos);
            Vec2d nextRelVel = relVel + 0.5 * (a0 + a1) * predStep;

            if (nextRelPos.Length() <= primary.Radius + ship.BottomOffset * 0.5)
            {
                Vec2d impactRel = nextRelPos.Normalized() * primary.Radius;
                _points.Add(impactRel.ToVector2());
                _impactsBody = true;
                break;
            }

            // Check if the predicted path enters a child body's Sphere of Influence
            Vec2d worldPosAtT1 = primary.GetPositionAtOffset(t1) + nextRelPos;
            bool enteredChildSoi = false;
            for (int b = 0; b < world.Bodies.Count; b++)
            {
                var candidate = world.Bodies[b];
                if (candidate == primary || (candidate.OrbitParent != primary && !(primary == world.Sun && candidate.OrbitParent == null)))
                    continue;

                if ((worldPosAtT1 - candidate.GetPositionAtOffset(t1)).Length() <= candidate.SoiRadius)
                {
                    _points.Add(nextRelPos.ToVector2());
                    _soiEncounterRelPos = nextRelPos.ToVector2();
                    _soiEncounterBody = candidate;
                    postSoiBody = candidate;
                    postSoiRelPos = worldPosAtT1 - candidate.GetPositionAtOffset(t1);
                    postSoiRelVel = primary.GetVelocityAtOffset(t1) + nextRelVel - candidate.GetVelocityAtOffset(t1);
                    enteredChildSoi = true;
                    break;
                }
            }

            if (enteredChildSoi)
                break;

            if (primary != world.Sun && nextRelPos.Length() > primary.SoiRadius)
            {
                _points.Add(nextRelPos.ToVector2());
                _soiExitRelPos = nextRelPos.ToVector2();
                if (primary.OrbitParent != null)
                {
                    postSoiBody = primary.OrbitParent;
                    postSoiRelPos = worldPosAtT1 - postSoiBody.GetPositionAtOffset(t1);
                    postSoiRelVel = primary.GetVelocityAtOffset(t1) + nextRelVel - postSoiBody.GetVelocityAtOffset(t1);
                }
                break;
            }

            double angle = Math.Atan2(nextRelPos.Y, nextRelPos.X);
            sweptAngle += Math.Abs(WrapAngleDouble(angle - prevAngle));
            prevAngle = angle;

            if (i > 20 && sweptAngle >= Math.PI * 2.0)
                break;

            _points.Add(nextRelPos.ToVector2());
            relPos = nextRelPos;
            relVel = nextRelVel;
        }

        if (postSoiBody != null)
            PredictPostSoiTrajectory(postSoiBody, postSoiRelPos, postSoiRelVel, world.Sun, ship.BottomOffset);

        UpdateAnalyticalApsides(ship.PositionD - primary.PositionD, ship.VelocityD - primary.VelocityD, primary, world.Sun, ship.BottomOffset, primaryChanged, dt);
    }

    private void PredictPostSoiTrajectory(
        CelestialBody body,
        Vec2d relPos,
        Vec2d relVel,
        CelestialBody sun,
        float shipBottomOffset)
    {
        _postSoiReferenceBody = body;

        double predStep = ComputePredictionStep(relPos, relVel, body);
        double prevAngle = Math.Atan2(relPos.Y, relPos.X);
        double sweptAngle = 0.0;

        _postSoiPoints.Add(relPos.ToVector2());

        for (int i = 0; i < SimConstants.MaxPredictionSteps; i++)
        {
            Vec2d a0 = ComputeBodyGravity(body, relPos);
            Vec2d nextRelPos = relPos + relVel * predStep + 0.5 * a0 * (predStep * predStep);
            Vec2d a1 = ComputeBodyGravity(body, nextRelPos);
            Vec2d nextRelVel = relVel + 0.5 * (a0 + a1) * predStep;

            if (nextRelPos.Length() <= body.Radius + shipBottomOffset * 0.5)
            {
                _postSoiPoints.Add((nextRelPos.Normalized() * body.Radius).ToVector2());
                break;
            }

            if (body != sun && nextRelPos.Length() > body.SoiRadius)
            {
                _postSoiPoints.Add(nextRelPos.ToVector2());
                break;
            }

            double angle = Math.Atan2(nextRelPos.Y, nextRelPos.X);
            sweptAngle += Math.Abs(WrapAngleDouble(angle - prevAngle));
            prevAngle = angle;

            if (i > 20 && sweptAngle >= Math.PI * 2.0)
                break;

            _postSoiPoints.Add(nextRelPos.ToVector2());
            relPos = nextRelPos;
            relVel = nextRelVel;
        }
    }

    private static Vec2d ComputeBodyGravity(CelestialBody body, Vec2d relPos)
    {
        double distSq = relPos.LengthSquared();
        if (distSq <= 1.0)
            return Vec2d.Zero;

        double dist = Math.Sqrt(distSq);
        return -relPos * (body.Gm / (distSq * dist));
    }

    private static double ComputePredictionStep(Vec2d relPos, Vec2d relVel, CelestialBody primary)
    {
        double r = Math.Max(relPos.Length(), primary.Radius);
        double energy = 0.5 * relVel.LengthSquared() - primary.Gm / r;
        if (energy < 0.0)
        {
            double semiMajor = -primary.Gm / (2.0 * energy);
            if (semiMajor > 0.0)
            {
                double period = 2.0 * Math.PI * Math.Sqrt(semiMajor * semiMajor * semiMajor / primary.Gm);
                return Math.Clamp(period / 360.0, 0.10, 8.0);
            }
        }

        double localPeriod = 2.0 * Math.PI * Math.Sqrt(r * r * r / primary.Gm);
        return Math.Clamp(localPeriod / 240.0, 0.12, 4.0);
    }

    private static double WrapAngleDouble(double angle)
    {
        while (angle > Math.PI) angle -= Math.PI * 2.0;
        while (angle < -Math.PI) angle += Math.PI * 2.0;
        return angle;
    }

    public static OrbitTelemetry ComputeTelemetry(ShipController ship, CelestialBody primary)
    {
        Vec2d relPos = ship.PositionD - primary.PositionD;
        Vec2d relVel = ship.VelocityD - primary.VelocityD;
        double r = relPos.Length();
        float altitude = (float)Math.Max(0.0, r - primary.Radius - ship.BottomOffset);
        float speed = (float)relVel.Length();

        if (ship.LandedBody != null)
            return new OrbitTelemetry($"LANDED ON {ship.LandedBody.Name.ToUpperInvariant()}", new Color(190, 220, 255), string.Empty, speed, altitude);

        double energy = 0.5 * speed * speed - primary.Gm / r;
        double angularMomentum = relPos.X * relVel.Y - relPos.Y * relVel.X;

        if (energy >= 0.0)
            return new OrbitTelemetry($"ESCAPE FROM {primary.Name.ToUpperInvariant()}", new Color(110, 225, 255), string.Empty, speed, altitude);

        double semiMajor = -primary.Gm / (2.0 * energy);
        double eccSq = Math.Max(0.0, 1.0 + (2.0 * energy * angularMomentum * angularMomentum) / (primary.Gm * primary.Gm));
        double ecc = Math.Sqrt(eccSq);
        double periapsisR = semiMajor * (1.0 - ecc);
        double apoapsisR = semiMajor * (1.0 + ecc);
        double periapsisAlt = periapsisR - primary.Radius;
        double apoapsisAlt = apoapsisR - primary.Radius;
        string details = $"Periapsis: {periapsisAlt:0} m   Apoapsis: {apoapsisAlt:0} m";

        if (apoapsisR > primary.SoiRadius)
            return new OrbitTelemetry($"ESCAPING {primary.Name.ToUpperInvariant()} SOI", new Color(110, 225, 255), details, speed, altitude);
        if (periapsisAlt > primary.AtmosphereThickness + 5.0)
            return new OrbitTelemetry($"STABLE ORBIT ({primary.Name.ToUpperInvariant()})", new Color(110, 240, 145), details, speed, altitude, IsStableOrbit: true);
        if (periapsisAlt > 5.0 && primary.AtmosphereThickness > 0f)
            return new OrbitTelemetry("DECAYING ORBIT (IN ATMOSPHERE)", new Color(255, 220, 110), details, speed, altitude);

        return new OrbitTelemetry($"SUBORBITAL ({primary.Name.ToUpperInvariant()})", new Color(255, 195, 100), details, speed, altitude);
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, CameraController camera, Vector2 screenCenter, Viewport viewport)
    {
        if (_points.Count < 2 || _referenceBody == null)
            return;

        if (_postSoiPoints.Count >= 2 && _postSoiReferenceBody != null)
            DrawDashedPolyline(spriteBatch, pixel, camera, screenCenter, viewport, _postSoiReferenceBody.Position, _postSoiPoints, new Color(100, 175, 255) * 0.42f);

        Vector2 refOrigin = _referenceBody.Position;
        Color lineColor = (_impactsBody ? new Color(255, 185, 95) : new Color(110, 225, 255)) * 0.9f;
        DrawDashedPolyline(spriteBatch, pixel, camera, screenCenter, viewport, refOrigin, _points, lineColor);

        if (_impactsBody)
        {
            Vector2 impactScreen = camera.WorldToScreen(refOrigin + _points[^1], screenCenter);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, impactScreen, 5f, 16, new Color(255, 120, 80) * 0.9f, 1.5f);
        }

        if (_apoapsisRelPos.HasValue)
            DrawApsisMarker(spriteBatch, pixel, font, camera.WorldToScreen(refOrigin + _apoapsisRelPos.Value, screenCenter), pointUp: true, new Color(110, 230, 255), "Ap", viewport);

        if (_periapsisRelPos.HasValue)
            DrawApsisMarker(spriteBatch, pixel, font, camera.WorldToScreen(refOrigin + _periapsisRelPos.Value, screenCenter), pointUp: false, new Color(255, 200, 90), "Pe", viewport);

        if (_soiEncounterRelPos.HasValue && _soiEncounterBody != null)
        {
            Vector2 encScreen = camera.WorldToScreen(refOrigin + _soiEncounterRelPos.Value, screenCenter);
            DrawSoiMarker(spriteBatch, pixel, font, encScreen, new Color(235, 130, 255), $"-> {_soiEncounterBody.Name} SOI", viewport);
        }

        if (_soiExitRelPos.HasValue)
        {
            Vector2 exitScreen = camera.WorldToScreen(refOrigin + _soiExitRelPos.Value, screenCenter);
            DrawSoiMarker(spriteBatch, pixel, font, exitScreen, new Color(180, 225, 255), "SOI Exit", viewport);
        }
    }

    private static void DrawDashedPolyline(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        CameraController camera,
        Vector2 screenCenter,
        Viewport viewport,
        Vector2 origin,
        IReadOnlyList<Vector2> points,
        Color color)
    {
        const float dashLength = 10f;
        const float gapLength = 7f;
        const float margin = 24f;
        float cycle = dashLength + gapLength;
        float distAccum = 0f;

        float minX = -margin;
        float minY = -margin;
        float maxX = viewport.Width + margin;
        float maxY = viewport.Height + margin;

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 a = camera.WorldToScreen(origin + points[i], screenCenter);
            Vector2 b = camera.WorldToScreen(origin + points[i + 1], screenCenter);
            Vector2 seg = b - a;
            float segLen = seg.Length();
            if (segLen < 0.01f)
                continue;

            if (!ClipSegmentToRect(a, b, minX, minY, maxX, maxY, out float t0, out float t1))
            {
                distAccum += segLen;
                continue;
            }

            Vector2 dir = seg / segLen;
            Vector2 startPt = a + seg * t0;
            float visibleLen = (t1 - t0) * segLen;
            distAccum += t0 * segLen;

            float posInSeg = 0f;
            while (posInSeg < visibleLen)
            {
                float phase = distAccum % cycle;
                if (phase < dashLength)
                {
                    float drawLen = MathF.Min(dashLength - phase, visibleLen - posInSeg);
                    DrawPrimitives.DrawLine(spriteBatch, pixel, startPt + dir * posInSeg, startPt + dir * (posInSeg + drawLen), color, 2f);
                    posInSeg += drawLen;
                    distAccum += drawLen;
                }
                else
                {
                    float skipLen = MathF.Min(cycle - phase, visibleLen - posInSeg);
                    posInSeg += skipLen;
                    distAccum += skipLen;
                }
            }

            distAccum += (1f - t1) * segLen;
        }
    }

    private static bool ClipSegmentToRect(
        Vector2 a,
        Vector2 b,
        float minX,
        float minY,
        float maxX,
        float maxY,
        out float t0,
        out float t1)
    {
        t0 = 0f;
        t1 = 1f;
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;

        bool ClipEdge(float p, float q, ref float enter, ref float exit)
        {
            if (MathF.Abs(p) < 1e-6f)
                return q >= 0f;

            float r = q / p;
            if (p < 0f)
            {
                if (r > exit) return false;
                if (r > enter) enter = r;
            }
            else
            {
                if (r < enter) return false;
                if (r < exit) exit = r;
            }
            return true;
        }

        return ClipEdge(-dx, a.X - minX, ref t0, ref t1) &&
               ClipEdge(dx, maxX - a.X, ref t0, ref t1) &&
               ClipEdge(-dy, a.Y - minY, ref t0, ref t1) &&
               ClipEdge(dy, maxY - a.Y, ref t0, ref t1);
    }

    private static void DrawSoiMarker(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Vector2 screenPos,
        Color color,
        string label,
        Viewport viewport)
    {
        if (screenPos.X < -40f || screenPos.X > viewport.Width + 40f ||
            screenPos.Y < -40f || screenPos.Y > viewport.Height + 40f)
            return;

        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, screenPos, 7f, 20, color, 2f);
        spriteBatch.Draw(pixel, screenPos - new Vector2(2f, 2f), null, color, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0f);
        spriteBatch.DrawString(font, label, screenPos + new Vector2(10f, -10f), color, 0f, Vector2.Zero, 0.72f, SpriteEffects.None, 0f);
    }

    private void UpdateAnalyticalApsides(
        Vec2d relPos,
        Vec2d relVel,
        CelestialBody primary,
        CelestialBody sun,
        float shipBottomOffset,
        bool snap,
        float dt)
    {
        double r = relPos.Length();
        if (r < 1.0)
        {
            _apoapsisRelPos = null;
            _periapsisRelPos = null;
            return;
        }

        double vSq = relVel.LengthSquared();
        double energy = 0.5 * vSq - primary.Gm / r;
        double rvDot = Vec2d.Dot(relPos, relVel);

        // 2D eccentricity vector points directly toward periapsis.
        Vec2d eccVec = ((vSq - primary.Gm / r) * relPos - rvDot * relVel) / primary.Gm;
        double ecc = eccVec.Length();

        if (ecc < 1e-4)
        {
            _apoapsisRelPos = null;
            _periapsisRelPos = null;
            return;
        }

        Vec2d peDir = eccVec / ecc;
        double h = relPos.X * relVel.Y - relPos.Y * relVel.X;
        double semiLatus = (h * h) / primary.Gm;

        Vector2? targetAp = null;
        Vector2? targetPe = null;

        double peRadius = semiLatus / (1.0 + ecc);
        bool peAboveSurface = peRadius > primary.Radius + shipBottomOffset * 0.5;
        bool peWithinSoi = primary == sun || peRadius <= primary.SoiRadius;

        if (energy < 0.0)
        {
            double apRadius = semiLatus / (1.0 - ecc);
            bool apWithinSoi = primary == sun || apRadius <= primary.SoiRadius;
            if (apWithinSoi && (peAboveSurface || rvDot > 0.0))
                targetAp = (-peDir * apRadius).ToVector2();

            if (peAboveSurface && peWithinSoi)
                targetPe = (peDir * peRadius).ToVector2();
        }
        else if (rvDot < 0.0 && peAboveSurface && peWithinSoi)
        {
            targetPe = (peDir * peRadius).ToVector2();
        }

        float smooth = snap ? 1f : 1f - MathF.Exp(-14f * MathF.Max(dt, 0.001f));
        _apoapsisRelPos = targetAp.HasValue
            ? (_apoapsisRelPos.HasValue ? Vector2.Lerp(_apoapsisRelPos.Value, targetAp.Value, smooth) : targetAp.Value)
            : null;
        _periapsisRelPos = targetPe.HasValue
            ? (_periapsisRelPos.HasValue ? Vector2.Lerp(_periapsisRelPos.Value, targetPe.Value, smooth) : targetPe.Value)
            : null;
    }

    private static void DrawApsisMarker(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Vector2 screenPos,
        bool pointUp,
        Color color,
        string label,
        Viewport viewport)
    {
        if (screenPos.X < -24f || screenPos.X > viewport.Width + 24f ||
            screenPos.Y < -24f || screenPos.Y > viewport.Height + 24f)
            return;

        float dir = pointUp ? -1f : 1f;
        const float half = 6f;

        Vector2 tip = screenPos + new Vector2(0f, dir * half);
        Vector2 left = screenPos + new Vector2(-half, -dir * half);
        Vector2 right = screenPos + new Vector2(half, -dir * half);

        DrawPrimitives.DrawLine(spriteBatch, pixel, tip, left, color, 2f);
        DrawPrimitives.DrawLine(spriteBatch, pixel, left, right, color, 2f);
        DrawPrimitives.DrawLine(spriteBatch, pixel, right, tip, color, 2f);

        spriteBatch.Draw(pixel, screenPos - new Vector2(1.5f, 1.5f), null, color, 0f, Vector2.Zero, 3f, SpriteEffects.None, 0f);
        spriteBatch.DrawString(font, label, screenPos + new Vector2(9f, -9f), color, 0f, Vector2.Zero, 0.72f, SpriteEffects.None, 0f);
    }
}
