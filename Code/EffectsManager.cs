using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal sealed class EffectsManager
{
    private readonly Star[] _stars;
    private readonly List<ExplosionParticle> _explosionParticles = new(64);
    private readonly List<RcsPuff> _rcsPuffs = new(48);
    private readonly List<SolarFlareRing> _solarFlares = new(4);
    private readonly Random _rng = new();

    private CelestialBody _crashBody;
    private Vector2 _crashLocalOffset;
    private float _explosionRingRadius;
    private float _explosionRingAlpha;
    private float _rcsSpawnTimer;
    private float _nextSolarFlareTimer = 4.5f;

    public bool HasActiveCrashSite => _crashBody != null;
    public Vector2 CrashWorldPosition => _crashBody != null ? _crashBody.Position + _crashLocalOffset : Vector2.Zero;

    public EffectsManager()
    {
        var starRng = new Random(42);
        _stars = new Star[600];
        for (int i = 0; i < _stars.Length; i++)
        {
            float brightness = 0.25f + (float)starRng.NextDouble() * 0.65f;
            _stars[i] = new Star(
                (float)starRng.NextDouble() - 0.5f,
                (float)starRng.NextDouble() - 0.5f,
                1f + (float)starRng.NextDouble() * 1.4f,
                new Color(brightness, brightness, MathF.Min(1f, brightness + 0.08f)));
        }
    }

    public void ClearExplosion()
    {
        _crashBody = null;
        _crashLocalOffset = Vector2.Zero;
        _explosionParticles.Clear();
        _rcsPuffs.Clear();
        _rcsSpawnTimer = 0f;
        _explosionRingRadius = 0f;
        _explosionRingAlpha = 0f;
    }

    public void UpdateRcsPuffs(float dt, ShipController ship, int turnSign)
    {
        for (int i = _rcsPuffs.Count - 1; i >= 0; i--)
        {
            var puff = _rcsPuffs[i];
            puff.Life -= dt;
            if (puff.Life <= 0f)
            {
                _rcsPuffs.RemoveAt(i);
                continue;
            }

            puff.OffsetFromShip += puff.RelativeVelocity * dt;
            puff.RelativeVelocity *= MathF.Exp(-1.8f * dt);
            _rcsPuffs[i] = puff;
        }

        if (turnSign == 0 || ship.LandedBody != null || ship.IsThrusting)
        {
            _rcsSpawnTimer = 0f;
            return;
        }

        _rcsSpawnTimer -= dt;
        if (_rcsSpawnTimer > 0f)
            return;

        _rcsSpawnTimer = 0.024f;
        Vector2 forward = new(MathF.Sin(ship.Rotation), -MathF.Cos(ship.Rotation));
        Vector2 right = new(MathF.Cos(ship.Rotation), MathF.Sin(ship.Rotation));
        // Turning left (-1) fires the nose thruster to the right (+right); turning right (+1) fires to the left (-right).
        Vector2 puffDir = turnSign < 0 ? right : -right;
        Vector2 nosePos = forward * (SimConstants.ShipWorldHeight * 0.36f) + puffDir * 1.4f;

        for (int i = 0; i < 2; i++)
        {
            float spread = ((float)_rng.NextDouble() - 0.5f) * 0.24f;
            float cos = MathF.Cos(spread);
            float sin = MathF.Sin(spread);
            Vector2 dir = new(puffDir.X * cos - puffDir.Y * sin, puffDir.X * sin + puffDir.Y * cos);
            float speed = 38f + (float)_rng.NextDouble() * 24f;

            _rcsPuffs.Add(new RcsPuff
            {
                OffsetFromShip = nosePos,
                RelativeVelocity = dir * speed,
                Life = 0.5f,
                MaxLife = 0.5f,
                StartRadius = 0.75f + (float)_rng.NextDouble() * 0.45f
            });
        }
    }

    public void DrawRcsPuffs(SpriteBatch spriteBatch, Texture2D puffTexture, ShipController ship)
    {
        Vector2 origin = new(puffTexture.Width * 0.5f, puffTexture.Height * 0.5f);
        for (int i = 0; i < _rcsPuffs.Count; i++)
        {
            var puff = _rcsPuffs[i];
            float t = Math.Clamp(puff.Life / puff.MaxLife, 0f, 1f);
            float alpha = t * t * 0.85f;
            float worldDiameter = (puff.StartRadius + (1f - t) * 1.8f) * 2f;
            float scale = worldDiameter / puffTexture.Width;
            spriteBatch.Draw(
                puffTexture,
                ship.Position + puff.OffsetFromShip,
                null,
                Color.White * alpha,
                0f,
                origin,
                scale,
                SpriteEffects.None,
                0f);
        }
    }

    public void TriggerExplosion(CelestialBody body, Vector2 shipPos, Vector2 outwardNormal)
    {
        _crashBody = body;
        _crashLocalOffset = shipPos - body.Position;
        _explosionParticles.Clear();
        _explosionRingRadius = 6f;
        _explosionRingAlpha = 1f;

        float baseAngle = MathF.Atan2(outwardNormal.Y, outwardNormal.X);
        for (int i = 0; i < 48; i++)
        {
            float spread = ((float)_rng.NextDouble() - 0.5f) * MathF.PI * 1.1f;
            float angle = baseAngle + spread;
            float speed = 35f + (float)_rng.NextDouble() * 190f;
            float maxLife = 0.7f + (float)_rng.NextDouble() * 0.9f;
            float size = 3f + (float)_rng.NextDouble() * 6f;

            Color color = (i % 3) switch
            {
                0 => new Color(255, 240, 160),
                1 => new Color(255, 145, 45),
                _ => new Color(235, 70, 40)
            };

            _explosionParticles.Add(new ExplosionParticle
            {
                LocalOffset = _crashLocalOffset,
                Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed,
                Color = color,
                Size = size,
                Life = maxLife,
                MaxLife = maxLife
            });
        }
    }

    public void UpdateExplosion(float dt)
    {
        if (_explosionRingAlpha > 0f)
        {
            _explosionRingRadius += 190f * dt;
            _explosionRingAlpha = MathF.Max(0f, _explosionRingAlpha - 1.1f * dt);
        }

        for (int i = _explosionParticles.Count - 1; i >= 0; i--)
        {
            var p = _explosionParticles[i];
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                _explosionParticles.RemoveAt(i);
                continue;
            }

            p.LocalOffset += p.Velocity * dt;
            p.Velocity *= MathF.Exp(-1.6f * dt);
            _explosionParticles[i] = p;
        }
    }

    public void UpdateSolarFlares(float dt)
    {
        for (int i = _solarFlares.Count - 1; i >= 0; i--)
        {
            var flare = _solarFlares[i];
            flare.Life -= dt;
            if (flare.Life <= 0f)
                _solarFlares.RemoveAt(i);
            else
                _solarFlares[i] = flare;
        }

        _nextSolarFlareTimer -= dt;
        if (_nextSolarFlareTimer <= 0f)
        {
            _nextSolarFlareTimer = 6.5f + (float)_rng.NextDouble() * 6.5f;
            if (_solarFlares.Count < 2)
            {
                float maxLife = 3.5f + (float)_rng.NextDouble() * 2.0f;
                _solarFlares.Add(new SolarFlareRing
                {
                    Angle = (float)(_rng.NextDouble() * Math.PI * 2.0),
                    LoopRadiusFactor = 0.08f + (float)_rng.NextDouble() * 0.06f,
                    Life = maxLife,
                    MaxLife = maxLife
                });
            }
        }
    }

    public void DrawSolarEffects(SpriteBatch spriteBatch, Texture2D puffTexture, CelestialBody sun, float time)
    {
        Vector2 origin = new(puffTexture.Width * 0.5f, puffTexture.Height * 0.5f);

        // Subtle animated flame shimmer around the Sun's limb
        const int flameCount = 28;
        for (int i = 0; i < flameCount; i++)
        {
            float baseAngle = i * (MathF.PI * 2f / flameCount);
            float sway = 0.035f * MathF.Sin(time * 1.4f + i * 2.1f);
            float angle = baseAngle + sway;
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 2.7f + i * 1.7f);
            float pulse2 = 0.5f + 0.5f * MathF.Cos(time * 1.9f + i * 2.9f);

            Vector2 dir = new(MathF.Cos(angle), MathF.Sin(angle));
            float radialDist = sun.Radius * (0.985f + 0.045f * pulse);
            float diameter = sun.Radius * (0.14f + 0.07f * pulse2);
            float alpha = 0.14f + 0.12f * pulse;
            Color flameColor = Color.Lerp(new Color(255, 130, 35), new Color(255, 205, 85), pulse2) * alpha;

            spriteBatch.Draw(
                puffTexture,
                sun.Position + dir * radialDist,
                null,
                flameColor,
                0f,
                origin,
                diameter / puffTexture.Width,
                SpriteEffects.None,
                0f);
        }

        // Uncommon ring-shaped solar flares anchored to the Sun's surface (never erupting away)
        for (int f = 0; f < _solarFlares.Count; f++)
        {
            var flare = _solarFlares[f];
            float progress = 1f - Math.Clamp(flare.Life / flare.MaxLife, 0f, 1f);
            float alpha = MathF.Sin(MathF.PI * progress);
            if (alpha <= 0.01f)
                continue;

            Vector2 radial = new(MathF.Cos(flare.Angle), MathF.Sin(flare.Angle));
            Vector2 ringCenter = sun.Position + radial * (sun.Radius * 0.96f);
            float ringRadius = sun.Radius * flare.LoopRadiusFactor;

            const int ringSegments = 66;
            float dotDiameter = ringRadius * 0.34f;
            float coreDiameter = ringRadius * 0.18f;
            for (int s = 0; s < ringSegments; s++)
            {
                float a = s * (MathF.PI * 2f / ringSegments);
                Vector2 pos = ringCenter + new Vector2(MathF.Cos(a), MathF.Sin(a)) * ringRadius;
                spriteBatch.Draw(
                    puffTexture,
                    pos,
                    null,
                    new Color(255, 170, 55) * (0.34f * alpha),
                    0f,
                    origin,
                    dotDiameter / puffTexture.Width,
                    SpriteEffects.None,
                    0f);
                spriteBatch.Draw(
                    puffTexture,
                    pos,
                    null,
                    new Color(255, 235, 165) * (0.24f * alpha),
                    0f,
                    origin,
                    coreDiameter / puffTexture.Width,
                    SpriteEffects.None,
                    0f);
            }
        }
    }

    public void DrawCometTail(SpriteBatch spriteBatch, Texture2D puffTexture, CelestialBody comet, CelestialBody sun, float time)
    {
        if (puffTexture == null)
            return;

        Vector2 away = comet.Position - sun.Position;
        float dist = away.Length();
        if (dist >= SimConstants.JupiterOrbitRadius || dist < 1f)
            return;

        Vector2 awayDir = away / dist;
        float intensity = Math.Clamp((SimConstants.JupiterOrbitRadius - dist) / (SimConstants.JupiterOrbitRadius - 65000f), 0.15f, 1f);
        float tailLength = comet.Radius * (8f + 14f * intensity);
        Vector2 origin = new(puffTexture.Width * 0.5f, puffTexture.Height * 0.5f);

        const int segments = 28;
        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)(segments - 1);
            float distAlong = comet.Radius * 0.35f + t * tailLength;
            float shimmer = MathF.Sin(time * 6.5f - t * 9f) * comet.Radius * 0.14f * t;
            Vector2 perp = new(-awayDir.Y, awayDir.X);
            Vector2 pos = comet.Position + awayDir * distAlong + perp * shimmer;

            float width = comet.Radius * MathHelper.Lerp(1.6f, 0.22f, t) * (0.75f + 0.35f * intensity);
            float alpha = (1f - t) * (1f - t) * (0.35f + 0.55f * intensity);

            // Outer soft blue ion glow
            spriteBatch.Draw(
                puffTexture,
                pos,
                null,
                new Color(55, 145, 255) * (alpha * 0.5f),
                0f,
                origin,
                (width * 1.9f) / puffTexture.Width,
                SpriteEffects.None,
                0f);

            // Brighter cyan-blue core streak
            spriteBatch.Draw(
                puffTexture,
                pos,
                null,
                new Color(145, 225, 255) * (alpha * 0.85f),
                0f,
                origin,
                width / puffTexture.Width,
                SpriteEffects.None,
                0f);
        }
    }

    public void DrawStars(SpriteBatch spriteBatch, Texture2D pixel, Viewport viewport, float alphaScale, float cameraRotation = 0f)
    {
        if (alphaScale <= 0.01f)
            return;

        Vector2 screenCenter = new(viewport.Width * 0.5f, viewport.Height * 0.5f);
        float diag = MathF.Sqrt(viewport.Width * viewport.Width + viewport.Height * viewport.Height);
        float cos = MathF.Cos(cameraRotation);
        float sin = MathF.Sin(cameraRotation);

        for (int i = 0; i < _stars.Length; i++)
        {
            ref readonly var star = ref _stars[i];
            float sx = star.X * diag;
            float sy = star.Y * diag;
            Vector2 pos = new(
                screenCenter.X + sx * cos - sy * sin,
                screenCenter.Y + sx * sin + sy * cos);

            if (pos.X < -4f || pos.X > viewport.Width + 4f || pos.Y < -4f || pos.Y > viewport.Height + 4f)
                continue;

            spriteBatch.Draw(
                pixel,
                pos,
                null,
                star.Color * alphaScale,
                0f,
                Vector2.Zero,
                star.Size,
                SpriteEffects.None,
                0f);
        }
    }

    public void DrawExhaustFlame(SpriteBatch spriteBatch, Texture2D puffTexture, ShipController ship, float time)
    {
        float flicker = 0.85f + 0.3f * MathF.Sin(time * 55f);
        Vector2 forward = new(MathF.Sin(ship.Rotation), -MathF.Cos(ship.Rotation));
        Vector2 nozzle = ship.Position - forward * (ship.BottomOffset - 0.6f);
        float flameLen = 11f * flicker * MathF.Max(0.4f, ship.ThrustThrottle);
        Vector2 origin = new(puffTexture.Width * 0.5f, puffTexture.Height * 0.5f);

        const int outerSteps = 10;
        for (int i = 0; i < outerSteps; i++)
        {
            float t = i / (float)(outerSteps - 1);
            Vector2 pos = nozzle - forward * (flameLen * t);
            float diameter = MathHelper.Lerp(5.4f, 1.4f, t);
            float alpha = MathHelper.Lerp(0.95f, 0.2f, t);
            Color outerColor = Color.Lerp(new Color(255, 195, 75), new Color(255, 105, 20), t) * alpha;
            spriteBatch.Draw(puffTexture, pos, null, outerColor, 0f, origin, diameter / puffTexture.Width, SpriteEffects.None, 0f);
        }

        const int coreSteps = 6;
        float coreLen = flameLen * 0.55f;
        for (int i = 0; i < coreSteps; i++)
        {
            float t = i / (float)(coreSteps - 1);
            Vector2 pos = nozzle - forward * (coreLen * t);
            float diameter = MathHelper.Lerp(3.2f, 0.9f, t);
            float alpha = MathHelper.Lerp(0.95f, 0.35f, t);
            spriteBatch.Draw(puffTexture, pos, null, new Color(255, 245, 175) * alpha, 0f, origin, diameter / puffTexture.Width, SpriteEffects.None, 0f);
        }
    }

    public void DrawReentryFlames(SpriteBatch spriteBatch, Texture2D pixel, ShipController ship, CelestialBody primary, float time)
    {
        if (primary.AtmosphereThickness <= 0f)
            return;

        float altitude = ship.GetAltitude(primary);
        float density = CelestialBody.GetAtmosphereDensity(primary, altitude);
        if (density <= 0f)
            return;

        Vector2 relVel = ship.Velocity - primary.Velocity;
        float airspeed = relVel.Length();
        if (airspeed <= SimConstants.ReentryFlameSpeed)
            return;

        float heat = Math.Clamp((airspeed - SimConstants.ReentryFlameSpeed) / 300f, 0.2f, 1f) *
                     Math.Clamp(density * 3.5f, 0.25f, 1f);
        float flicker = 0.85f + 0.25f * MathF.Sin(time * 75f);

        Vector2 velDir = relVel / airspeed;
        Vector2 perp = new(-velDir.Y, velDir.X);
        Vector2 bow = ship.Position + velDir * 14.5f;
        float tailLen = (15.5f + 13f * heat) * flicker;

        Color outerColor = new Color(255, 95, 25) * (0.75f * heat);
        Color innerColor = new Color(255, 225, 120) * (0.85f * heat);

        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 shoulder = ship.Position + velDir * 3.6f + perp * (side * 9.5f);
            Vector2 tail = shoulder - velDir * tailLen + perp * (side * 3.6f);
            DrawPrimitives.DrawLine(spriteBatch, pixel, bow, shoulder, outerColor, 4.2f);
            DrawPrimitives.DrawLine(spriteBatch, pixel, shoulder, tail, outerColor, 3f);
            DrawPrimitives.DrawLine(spriteBatch, pixel, bow - velDir * 1.2f, shoulder - velDir * 1.2f, innerColor, 1.8f);
        }
    }

    public void DrawExplosionParticles(SpriteBatch spriteBatch, Texture2D puffTexture)
    {
        if (_crashBody == null || _explosionParticles.Count == 0)
            return;

        Vector2 bodyPos = _crashBody.Position;
        Vector2 origin = new(puffTexture.Width * 0.5f, puffTexture.Height * 0.5f);
        for (int i = 0; i < _explosionParticles.Count; i++)
        {
            var p = _explosionParticles[i];
            float alpha = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            float diameter = p.Size * (0.5f + 0.5f * alpha) * 1.6f;
            spriteBatch.Draw(
                puffTexture,
                bodyPos + p.LocalOffset,
                null,
                p.Color * alpha,
                0f,
                origin,
                diameter / puffTexture.Width,
                SpriteEffects.None,
                0f);
        }
    }

    public void DrawExplosionRing(SpriteBatch spriteBatch, Texture2D pixel, CameraController camera, Vector2 screenCenter)
    {
        if (_crashBody == null || _explosionRingAlpha <= 0.01f)
            return;

        Vector2 crashScreen = camera.WorldToScreen(CrashWorldPosition, screenCenter);
        DrawPrimitives.DrawCircleOutline(
            spriteBatch,
            pixel,
            crashScreen,
            _explosionRingRadius * camera.Zoom,
            48,
            new Color(255, 165, 70) * _explosionRingAlpha,
            2.5f);
    }

    public static Texture2D CreateRadialGlowTexture(
        GraphicsDevice graphicsDevice,
        int size,
        float innerNorm,
        Color baseColor,
        float maxAlpha,
        float falloff)
    {
        var tex = new Texture2D(graphicsDevice, size, size);
        var pixels = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                float alpha = 0f;
                if (dist <= 1f)
                {
                    if (dist <= innerNorm)
                    {
                        alpha = maxAlpha;
                    }
                    else
                    {
                        float t = (dist - innerNorm) / (1f - innerNorm);
                        alpha = maxAlpha * MathF.Pow(1f - t, falloff);
                    }
                }

                pixels[y * size + x] = new Color(
                    (byte)(baseColor.R * alpha),
                    (byte)(baseColor.G * alpha),
                    (byte)(baseColor.B * alpha),
                    (byte)(255 * alpha));
            }
        }

        tex.SetData(pixels);
        return tex;
    }

    private readonly record struct Star(float X, float Y, float Size, Color Color);

    private struct ExplosionParticle
    {
        public Vector2 LocalOffset;
        public Vector2 Velocity;
        public Color Color;
        public float Size;
        public float Life;
        public float MaxLife;
    }

    private struct RcsPuff
    {
        public Vector2 OffsetFromShip;
        public Vector2 RelativeVelocity;
        public float Life;
        public float MaxLife;
        public float StartRadius;
    }

    private struct SolarFlareRing
    {
        public float Angle;
        public float LoopRadiusFactor;
        public float Life;
        public float MaxLife;
    }
}
