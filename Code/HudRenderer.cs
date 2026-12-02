using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal sealed class HudRenderer
{
    public bool ShowBottomControlsHint { get; set; }
    public bool ShowSoiCircles { get; set; }

    public void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Viewport viewport,
        ShipController ship,
        SolarSystemSetup world,
        CameraController camera,
        int timeWarp,
        double missionElapsedSeconds,
        CelestialBody encounterBody = null,
        string soiBannerText = null,
        float soiBannerTimer = 0f,
        float mysteryBannerTimer = 0f)
    {
        var primary = ship.GetFocusBody(world.Bodies, world.Sun);
        var telemetry = OrbitPredictor.ComputeTelemetry(ship, primary);

        string viewLabel = camera.Mode switch
        {
            CameraMode.SolarMap => "SOLAR SYSTEM VIEW",
            CameraMode.PlanetaryMap => primary == world.Sun ? "INTERPLANETARY COAST VIEW" : $"{primary.Name.ToUpperInvariant()} SYSTEM VIEW",
            CameraMode.CloseShip => "SHIP ZOOM",
            _ => "FLIGHT CAM"
        };

        float y = 16f;
        void DrawCenteredTelemetryLine(string text, Color color)
        {
            Vector2 size = font.MeasureString(text);
            spriteBatch.DrawString(font, text, new Vector2((viewport.Width - size.X) * 0.5f, y), color);
            y += 34f;
        }

        DrawCenteredTelemetryLine($"STATUS: {telemetry.Status}", telemetry.StatusColor);
        DrawCenteredTelemetryLine($"Speed: {telemetry.Speed:0.0} m/s   Altitude: {telemetry.Altitude:0.0} m", Color.White * 0.9f);

        if (!string.IsNullOrEmpty(telemetry.OrbitDetails))
            DrawCenteredTelemetryLine(telemetry.OrbitDetails, Color.White * 0.8f);

        DrawCenteredTelemetryLine($"View: {viewLabel}", Color.LightSkyBlue * 0.85f);

        if (ship.IsAutoCircularizing)
            DrawCenteredTelemetryLine("AUTOPILOT: CIRCULARIZING ORBIT [C to cancel]", new Color(110, 240, 180));

        if (encounterBody != null)
            DrawCenteredTelemetryLine($"ENCOUNTER: {encounterBody.Name.ToUpperInvariant()} SOI", new Color(235, 130, 255));

        DrawFuelGauge(spriteBatch, pixel, font, viewport, ship);
        if (ship.Heat > 1f || ship.IsHeating)
            DrawHeatGauge(spriteBatch, pixel, font, viewport, ship);

        DrawTimeWarpIndicator(spriteBatch, pixel, font, timeWarp);
        DrawMissionTimer(spriteBatch, pixel, font, missionElapsedSeconds);
        DrawAttitudeHoldButtons(spriteBatch, pixel, font, viewport, ship);

        if (camera.Mode == CameraMode.Flight || camera.IsMapMode)
            DrawShipDirectionIndicator(spriteBatch, pixel, font, viewport, ship, camera);

        if (camera.Mode == CameraMode.CloseShip)
            DrawShipCamTelemetry(spriteBatch, font, camera, ship, telemetry, viewport);

        int bannerY = (int)y + 12;
        if (soiBannerTimer > 0f && !string.IsNullOrEmpty(soiBannerText))
        {
            float alpha = Math.Clamp(soiBannerTimer / 0.4f, 0f, 1f);
            DrawCenteredBanner(
                spriteBatch,
                pixel,
                font,
                viewport,
                bannerY,
                soiBannerText,
                new Color(16, 20, 38),
                new Color(235, 130, 255),
                new Color(245, 175, 255),
                alpha);
            bannerY += 58;
        }

        if (camera.OrientationBannerTimer > 0f && !string.IsNullOrEmpty(camera.OrientationBannerText))
        {
            float alpha = Math.Clamp(camera.OrientationBannerTimer / 0.35f, 0f, 1f);
            Rectangle viewBanner = DrawCenteredBanner(
                spriteBatch,
                pixel,
                font,
                viewport,
                bannerY,
                camera.OrientationBannerText,
                new Color(12, 24, 38),
                new Color(110, 225, 255),
                new Color(165, 235, 255),
                alpha);

            const string reminderText = "Press [V] to switch";
            int reminderWidth = (int)MathF.Round(viewBanner.Width * (2f / 3f));
            Vector2 rawSubSize = font.MeasureString(reminderText);
            float subScale = MathF.Min(0.68f, (reminderWidth - 14f) / MathF.Max(1f, rawSubSize.X));
            Vector2 subSize = rawSubSize * subScale;
            int reminderHeight = (int)MathF.Ceiling(subSize.Y) + 12;
            Rectangle reminderRect = new(
                (viewport.Width - reminderWidth) / 2,
                viewBanner.Bottom + 4,
                reminderWidth,
                reminderHeight);

            spriteBatch.Draw(pixel, reminderRect, new Color(10, 18, 30) * (0.85f * alpha));
            DrawPrimitives.DrawRectOutline(spriteBatch, pixel, reminderRect, new Color(110, 225, 255) * (0.65f * alpha), 1.5f);
            spriteBatch.DrawString(
                font,
                reminderText,
                new Vector2(reminderRect.X + (reminderRect.Width - subSize.X) * 0.5f, reminderRect.Y + (reminderRect.Height - subSize.Y) * 0.5f),
                new Color(200, 235, 255) * (0.9f * alpha),
                0f,
                Vector2.Zero,
                subScale,
                SpriteEffects.None,
                0f);

            bannerY = reminderRect.Bottom + 10;
        }

        if (ship.Heat >= SimConstants.MaxHeat * 0.01f)
        {
            DrawCenteredBanner(
                spriteBatch,
                pixel,
                font,
                viewport,
                bannerY,
                "TEMPERATURE RISING - TIMEWARP DISABLED",
                new Color(38, 14, 12),
                new Color(255, 110, 65),
                new Color(255, 195, 120));
        }

        if (mysteryBannerTimer > 0f)
        {
            float elapsed = 12.0f - mysteryBannerTimer;
            int stage = elapsed < 3.0f ? 0 : elapsed < 6.0f ? 1 : 2;
            string mysteryText = stage switch
            {
                0 => "Anomalous Radio Signal Detected...",
                1 => "Message Translated...",
                _ => "Message Reads: \"This is not a place of honor.\""
            };
            float stageDuration = stage < 2 ? 3.0f : 6.0f;
            float localElapsed = elapsed - stage * 3.0f;
            float localRemaining = stageDuration - localElapsed;
            float alpha = Math.Clamp(MathF.Min(localElapsed / 0.25f, localRemaining / 0.35f), 0f, 1f);
            DrawCenteredBanner(
                spriteBatch,
                pixel,
                font,
                viewport,
                viewport.Height - 125,
                mysteryText,
                new Color(22, 14, 34),
                new Color(210, 145, 255),
                new Color(235, 200, 255),
                alpha);
        }

        if (ShowBottomControlsHint)
        {
            int bottomY = viewport.Height - 36;
            spriteBatch.DrawString(
                font,
                "[SPACE] Thrust  [A/D] Rotate  [C] Circularize  [N] Ship Zoom  [M] Map (Hold 1s: Flight)  [1-4] Warp  [R] Reset  [ESC] Menu",
                new Vector2(20f, bottomY),
                Color.White * 0.75f,
                0f,
                Vector2.Zero,
                0.74f,
                SpriteEffects.None,
                0f);
        }
    }

    public void DrawMapOverlays(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Viewport viewport,
        Vector2 screenCenter,
        CameraController camera,
        SolarSystemSetup world,
        ShipController ship,
        bool isGameOver)
    {
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Sun.Position, screenCenter), SimConstants.VenusOrbitRadius * camera.Zoom, 160, new Color(235, 215, 145) * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Sun.Position, screenCenter), SimConstants.EarthOrbitRadius * camera.Zoom, 180, Color.White * 0.07f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Sun.Position, screenCenter), SimConstants.MarsOrbitRadius * camera.Zoom, 180, new Color(225, 110, 90) * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Sun.Position, screenCenter), SimConstants.JupiterOrbitRadius * camera.Zoom, 200, new Color(235, 165, 105) * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Sun.Position, screenCenter), SimConstants.PlutoOrbitRadius * camera.Zoom, 200, new Color(185, 155, 165) * 0.08f, 1f);
        DrawEllipticalOrbitOutline(spriteBatch, pixel, camera, screenCenter, world.Comet, 180, new Color(120, 210, 255) * 0.12f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Earth.Position, screenCenter), SimConstants.MoonOrbitRadius * camera.Zoom, 140, Color.White * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Mars.Position, screenCenter), SimConstants.DeimosOrbitRadius * camera.Zoom, 96, Color.White * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Jupiter.Position, screenCenter), SimConstants.IoOrbitRadius * camera.Zoom, 96, Color.White * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Jupiter.Position, screenCenter), SimConstants.EuropaOrbitRadius * camera.Zoom, 110, Color.White * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Jupiter.Position, screenCenter), SimConstants.GanymedeOrbitRadius * camera.Zoom, 128, Color.White * 0.08f, 1f);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Jupiter.Position, screenCenter), SimConstants.CallistoOrbitRadius * camera.Zoom, 140, Color.White * 0.08f, 1f);

        if (ShowSoiCircles)
        {
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Venus.Position, screenCenter), world.Venus.SoiRadius * camera.Zoom, 96, new Color(235, 215, 145) * 0.08f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Earth.Position, screenCenter), world.Earth.SoiRadius * camera.Zoom, 120, new Color(110, 180, 255) * 0.08f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Mars.Position, screenCenter), world.Mars.SoiRadius * camera.Zoom, 120, new Color(225, 110, 90) * 0.08f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Jupiter.Position, screenCenter), world.Jupiter.SoiRadius * camera.Zoom, 140, new Color(235, 165, 105) * 0.08f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Pluto.Position, screenCenter), world.Pluto.SoiRadius * camera.Zoom, 96, new Color(185, 155, 165) * 0.08f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Moon.Position, screenCenter), world.Moon.SoiRadius * camera.Zoom, 96, new Color(160, 200, 255) * 0.09f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Io.Position, screenCenter), world.Io.SoiRadius * camera.Zoom, 64, new Color(235, 205, 130) * 0.09f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Europa.Position, screenCenter), world.Europa.SoiRadius * camera.Zoom, 64, new Color(180, 215, 240) * 0.09f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Ganymede.Position, screenCenter), world.Ganymede.SoiRadius * camera.Zoom, 80, new Color(200, 195, 185) * 0.09f, 1f);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Callisto.Position, screenCenter), world.Callisto.SoiRadius * camera.Zoom, 80, new Color(185, 175, 165) * 0.09f, 1f);
        }

        if (camera.IsMapMode || camera.Zoom < 0.25f)
        {
            Vector2 shipScreen = camera.WorldToScreen(ship.Position, screenCenter);
            DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, shipScreen, 10f, 24, new Color(110, 220, 255) * 0.9f, 1.5f);

            if (camera.Mode == CameraMode.SolarMap)
            {
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Venus.Position, screenCenter), 8f, 24, new Color(235, 215, 145) * 0.75f, 1.2f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Earth.Position, screenCenter), 8f, 24, new Color(100, 210, 130) * 0.75f, 1.2f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Mars.Position, screenCenter), 7f, 24, new Color(225, 110, 90) * 0.75f, 1.2f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Jupiter.Position, screenCenter), 9f, 24, new Color(235, 165, 105) * 0.8f, 1.3f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Pluto.Position, screenCenter), 6f, 20, new Color(185, 155, 165) * 0.75f, 1.1f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Comet.Position, screenCenter), 6f, 20, new Color(120, 210, 255) * 0.85f, 1.2f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Mystery.Position, screenCenter), 9f, 24, new Color(210, 175, 255) * 0.8f, 1.3f);
                DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, camera.WorldToScreen(world.Moon.Position, screenCenter), 5f, 16, Color.LightGray * 0.7f, 1f);
            }
        }

        if (!camera.IsMapMode)
            return;

        if (camera.Mode == CameraMode.SolarMap)
        {
            DrawMapLabel(spriteBatch, font, camera, world.Sun.Position, world.Sun.Radius, 14f, "Sun", new Color(255, 220, 100), screenCenter, viewport);
            DrawMapLabel(spriteBatch, font, camera, world.Venus.Position, world.Venus.Radius, 14f, "Venus", new Color(235, 215, 145), screenCenter, viewport);
            DrawMapLabel(spriteBatch, font, camera, world.Mars.Position, world.Mars.Radius, 14f, "Mars", new Color(235, 120, 100), screenCenter, viewport);
            DrawMapLabel(spriteBatch, font, camera, world.Jupiter.Position, world.Jupiter.Radius, 14f, "Jupiter", new Color(235, 165, 105), screenCenter, viewport);
            DrawMapLabel(spriteBatch, font, camera, world.Pluto.Position, world.Pluto.Radius, 12f, "Pluto", new Color(195, 165, 175), screenCenter, viewport);
            DrawMapLabel(spriteBatch, font, camera, world.Comet.Position, world.Comet.Radius, 12f, "Comet", new Color(140, 225, 255), screenCenter, viewport);
            DrawMapLabel(spriteBatch, font, camera, world.Mystery.Position, world.Mystery.Radius, 14f, "?", new Color(210, 175, 255), screenCenter, viewport);
        }
        else
        {
            var focus = ship.GetFocusBody(world.Bodies, world.Sun);
            if (focus == world.Venus)
                DrawMapLabel(spriteBatch, font, camera, world.Venus.Position, world.Venus.Radius, 14f, "Venus", new Color(235, 215, 145), screenCenter, viewport);
            else if (focus == world.Mars)
            {
                DrawMapLabel(spriteBatch, font, camera, world.Mars.Position, world.Mars.Radius, 14f, "Mars", new Color(235, 120, 100), screenCenter, viewport);
                DrawMapLabel(spriteBatch, font, camera, world.Deimos.Position, world.Deimos.Radius, 10f, "Deimos", Color.LightGray, screenCenter, viewport);
            }
            else if (focus == world.Deimos)
                DrawMapLabel(spriteBatch, font, camera, world.Deimos.Position, world.Deimos.Radius, 10f, "Deimos", Color.LightGray, screenCenter, viewport);
            else if (focus == world.Jupiter)
            {
                DrawMapLabel(spriteBatch, font, camera, world.Jupiter.Position, world.Jupiter.Radius, 14f, "Jupiter", new Color(235, 165, 105), screenCenter, viewport);
                DrawMapLabel(spriteBatch, font, camera, world.Io.Position, world.Io.Radius, 10f, "Io", Color.LightGray, screenCenter, viewport);
                DrawMapLabel(spriteBatch, font, camera, world.Europa.Position, world.Europa.Radius, 10f, "Europa", Color.LightGray, screenCenter, viewport);
                DrawMapLabel(spriteBatch, font, camera, world.Ganymede.Position, world.Ganymede.Radius, 10f, "Ganymede", Color.LightGray, screenCenter, viewport);
                DrawMapLabel(spriteBatch, font, camera, world.Callisto.Position, world.Callisto.Radius, 10f, "Callisto", Color.LightGray, screenCenter, viewport);
            }
            else if (focus == world.Io)
                DrawMapLabel(spriteBatch, font, camera, world.Io.Position, world.Io.Radius, 10f, "Io", Color.LightGray, screenCenter, viewport);
            else if (focus == world.Europa)
                DrawMapLabel(spriteBatch, font, camera, world.Europa.Position, world.Europa.Radius, 10f, "Europa", Color.LightGray, screenCenter, viewport);
            else if (focus == world.Ganymede)
                DrawMapLabel(spriteBatch, font, camera, world.Ganymede.Position, world.Ganymede.Radius, 10f, "Ganymede", Color.LightGray, screenCenter, viewport);
            else if (focus == world.Callisto)
                DrawMapLabel(spriteBatch, font, camera, world.Callisto.Position, world.Callisto.Radius, 10f, "Callisto", Color.LightGray, screenCenter, viewport);
            else if (focus == world.Pluto)
                DrawMapLabel(spriteBatch, font, camera, world.Pluto.Position, world.Pluto.Radius, 12f, "Pluto", new Color(195, 165, 175), screenCenter, viewport);
            else if (focus == world.Comet)
                DrawMapLabel(spriteBatch, font, camera, world.Comet.Position, world.Comet.Radius, 12f, "Comet", new Color(140, 225, 255), screenCenter, viewport);
            else if (focus == world.Mystery)
                DrawMapLabel(spriteBatch, font, camera, world.Mystery.Position, world.Mystery.Radius, 14f, "?", new Color(210, 175, 255), screenCenter, viewport);
        }

        DrawMapLabel(spriteBatch, font, camera, world.Earth.Position, world.Earth.Radius, 14f, "Earth", new Color(120, 230, 150), screenCenter, viewport);
        DrawMapLabel(spriteBatch, font, camera, world.Moon.Position, world.Moon.Radius, 12f, "Moon", Color.LightGray, screenCenter, viewport);

        if (!isGameOver)
            DrawMapLabel(spriteBatch, font, camera, ship.Position, SimConstants.ShipWorldHeight * 0.5f, 14f, "Ship", new Color(110, 225, 255), screenCenter, viewport);

        if (camera.Mode == CameraMode.SolarMap)
            DrawOffscreenShipIndicator(spriteBatch, pixel, font, camera, ship.Position, screenCenter, viewport);
    }

    private static void DrawEllipticalOrbitOutline(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        CameraController camera,
        Vector2 screenCenter,
        CelestialBody body,
        int segments,
        Color color,
        float thickness)
    {
        Vector2 prev = camera.WorldToScreen(body.GetOrbitPointAtEccentricAnomaly(0.0), screenCenter);
        for (int i = 1; i <= segments; i++)
        {
            double ea = (i / (double)segments) * Math.PI * 2.0;
            Vector2 next = camera.WorldToScreen(body.GetOrbitPointAtEccentricAnomaly(ea), screenCenter);
            DrawPrimitives.DrawLine(spriteBatch, pixel, prev, next, color, thickness);
            prev = next;
        }
    }

    private static int GetGaugeWidth(Viewport viewport) =>
        (int)(Math.Min(680, Math.Max(340, viewport.Width / 2 - 20)) * 0.85f * 0.90f);

    private static void DrawFuelGauge(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport, ShipController ship)
    {
        int barWidth = GetGaugeWidth(viewport);
        const int barHeight = 48;
        int x = viewport.Width - barWidth - 20;
        int y = 52;

        float pct = Math.Clamp(ship.Fuel / SimConstants.MaxFuel, 0f, 1f);
        Color fillColor = pct > 0.5f
            ? new Color(90, 225, 145)
            : pct > 0.2f
                ? new Color(255, 195, 80)
                : new Color(255, 90, 80);

        string label = ship.Fuel <= 0f ? "FUEL: EMPTY" : $"FUEL: {pct * 100f:0}%";
        Color labelColor = ship.Fuel <= 0f ? new Color(255, 100, 90) : Color.White * 0.92f;

        spriteBatch.DrawString(font, label, new Vector2(x, y - 34), labelColor);
        float deltaV = (ship.Fuel / SimConstants.FuelBurnRate) * SimConstants.ShipThrust;
        string dvText = $"Delta-V: {deltaV:0} m/s";
        Vector2 dvSize = font.MeasureString(dvText);
        spriteBatch.DrawString(font, dvText, new Vector2(x + barWidth - dvSize.X, y - 34), new Color(170, 235, 255) * 0.92f);
        Rectangle barRect = new(x, y, barWidth, barHeight);
        spriteBatch.Draw(pixel, barRect, new Color(10, 14, 24) * 0.85f);
        if (pct > 0f)
            spriteBatch.Draw(pixel, new Rectangle(x, y, Math.Max(2, (int)(barWidth * pct)), barHeight), fillColor);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, barRect, Color.White * 0.45f, 2f);
    }

    private static void DrawHeatGauge(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport, ShipController ship)
    {
        int barWidth = GetGaugeWidth(viewport);
        const int barHeight = 48;
        int x = viewport.Width - barWidth - 20;
        int y = 148;

        float pct = Math.Clamp(ship.Heat / SimConstants.MaxHeat, 0f, 1f);
        Color fillColor = pct > 0.75f
            ? new Color(255, 65, 55)
            : pct > 0.4f
                ? new Color(255, 130, 45)
                : new Color(255, 195, 75);

        string label = pct > 0.8f ? $"HEAT: {pct * 100f:0}% (CRITICAL)" : $"HEAT: {pct * 100f:0}%";
        Color labelColor = pct > 0.8f ? new Color(255, 110, 95) : new Color(255, 200, 120);

        spriteBatch.DrawString(font, label, new Vector2(x, y - 34), labelColor);
        Rectangle barRect = new(x, y, barWidth, barHeight);
        spriteBatch.Draw(pixel, barRect, new Color(20, 10, 10) * 0.85f);
        if (pct > 0f)
            spriteBatch.Draw(pixel, new Rectangle(x, y, Math.Max(2, (int)(barWidth * pct)), barHeight), fillColor);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, barRect, fillColor * 0.7f, 2f);
    }

    public static bool IsPointInCircle(Point point, Rectangle bounds)
    {
        float radius = bounds.Width * 0.5f;
        Vector2 delta = new(point.X - bounds.Center.X, point.Y - bounds.Center.Y);
        return delta.LengthSquared() <= radius * radius;
    }

    public static void GetAttitudeHoldButtonRects(
        Viewport viewport,
        out Rectangle progradeRect,
        out Rectangle retrogradeRect,
        out Rectangle circularizeRect)
    {
        const int size = 196; // ~80% of the previous 245px timewarp width
        const int gap = 12;
        int x = 20;
        int bottomY = viewport.Height - 20 - size;
        int progradeY = bottomY - gap - size;
        progradeRect = new Rectangle(x, progradeY, size, size);
        retrogradeRect = new Rectangle(x, bottomY, size, size);
        circularizeRect = new Rectangle(x + size + gap, bottomY, size, size);
    }

    private static void DrawAttitudeHoldButtons(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport, ShipController ship)
    {
        GetAttitudeHoldButtonRects(viewport, out Rectangle progradeRect, out Rectangle retrogradeRect, out Rectangle circularizeRect);
        DrawAttitudeButton(
            spriteBatch,
            pixel,
            font,
            progradeRect,
            "HOLD",
            "PROGRADE",
            "[Z]",
            ship.AttitudeHold == AttitudeHoldMode.Prograde,
            new Color(22, 62, 52),
            new Color(110, 240, 145),
            new Color(140, 255, 170));
        DrawAttitudeButton(
            spriteBatch,
            pixel,
            font,
            retrogradeRect,
            "HOLD",
            "RETROGRADE",
            "[X]",
            ship.AttitudeHold == AttitudeHoldMode.Retrograde,
            new Color(62, 34, 18),
            new Color(255, 185, 85),
            new Color(255, 210, 120));
        DrawAttitudeButton(
            spriteBatch,
            pixel,
            font,
            circularizeRect,
            "CIRCULARIZE",
            "ORBIT",
            "[C]",
            ship.IsAutoCircularizing,
            new Color(20, 52, 68),
            new Color(110, 225, 255),
            new Color(165, 240, 255));
    }

    private static void DrawAttitudeButton(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle rect,
        string line1,
        string line2,
        string keyHint,
        bool isActive,
        Color activeBg,
        Color activeBorder,
        Color activeText)
    {
        Color bg = (isActive ? activeBg : new Color(12, 18, 32)) * 0.9f;
        Color border = isActive ? activeBorder : Color.LightSkyBlue * 0.5f;
        Color textColor = isActive ? activeText : Color.LightSkyBlue;

        Vector2 center = new(rect.X + rect.Width * 0.5f, rect.Y + rect.Height * 0.5f);
        float radius = rect.Width * 0.5f;
        DrawPrimitives.DrawFilledCircle(spriteBatch, pixel, center, radius, bg);
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, center, radius, 64, border, 2.5f);

        const float scale = 0.85f;
        const float hintScale = 0.78f;
        Vector2 size1 = font.MeasureString(line1) * scale;
        Vector2 size2 = font.MeasureString(line2) * scale;
        Vector2 size3 = font.MeasureString(keyHint) * hintScale;
        const float lineGap = 5f;
        float totalHeight = size1.Y + lineGap + size2.Y + lineGap + size3.Y;
        float startY = rect.Y + (rect.Height - totalHeight) * 0.5f;

        spriteBatch.DrawString(font, line1, new Vector2(rect.X + (rect.Width - size1.X) * 0.5f, startY), textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(font, line2, new Vector2(rect.X + (rect.Width - size2.X) * 0.5f, startY + size1.Y + lineGap), textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(font, keyHint, new Vector2(rect.X + (rect.Width - size3.X) * 0.5f, startY + size1.Y + lineGap + size2.Y + lineGap), textColor * 0.85f, 0f, Vector2.Zero, hintScale, SpriteEffects.None, 0f);
    }

    private static void DrawTimeWarpIndicator(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, int timeWarp)
    {
        Color warpColor = timeWarp switch
        {
            <= 1 => Color.White,
            <= 4 => new Color(255, 225, 90),
            <= 16 => new Color(255, 150, 50),
            <= 128 => new Color(255, 70, 65),
            _ => new Color(185, 30, 35)
        };

        DrawHudBadge(
            spriteBatch,
            pixel,
            font,
            new Rectangle(20, 20, 368, 63),
            $"TIMEWARP: {timeWarp}x",
            warpColor * (timeWarp > 1 ? 0.9f : 0.6f),
            warpColor,
            1.4f);
    }

    private static void DrawMissionTimer(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, double missionElapsedSeconds)
    {
        int totalSeconds = Math.Max(0, (int)missionElapsedSeconds);
        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        DrawHudBadge(
            spriteBatch,
            pixel,
            font,
            new Rectangle(20, 93, 368, 63),
            $"{hours:00}:{minutes:00}:{seconds:00}",
            Color.LightSkyBlue * 0.55f,
            Color.White * 0.92f,
            1.4f);
    }

    private static void DrawHudBadge(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle badge,
        string text,
        Color border,
        Color textColor,
        float scale)
    {
        spriteBatch.Draw(pixel, badge, new Color(12, 18, 32) * 0.85f);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, badge, border, 2.5f);

        Vector2 textSize = font.MeasureString(text) * scale;
        Vector2 textPos = new(badge.X + (badge.Width - textSize.X) * 0.5f, badge.Y + (badge.Height - textSize.Y) * 0.5f);
        spriteBatch.DrawString(font, text, textPos, textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private static void DrawShipDirectionIndicator(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport, ShipController ship, CameraController camera)
    {
        const float radius = 68f;
        Vector2 center = new(viewport.Width - 96f, viewport.Height - 116f);
        float screenRot = ship.Rotation + camera.Rotation;
        Vector2 dir = new(MathF.Sin(screenRot), -MathF.Cos(screenRot));

        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, center, radius, 48, Color.LightSkyBlue * 0.55f, 3f);
        DrawPrimitives.DrawArrow(spriteBatch, pixel, center - dir * (radius * 0.45f), center + dir * (radius * 0.75f), new Color(110, 225, 255), 4f, 18f);

        const float labelScale = 0.9f;
        Vector2 labelSize = font.MeasureString("DIR") * labelScale;
        spriteBatch.DrawString(
            font,
            "DIR",
            new Vector2(center.X - labelSize.X * 0.5f, center.Y - radius - labelSize.Y - 6f),
            Color.LightSkyBlue * 0.85f,
            0f,
            Vector2.Zero,
            labelScale,
            SpriteEffects.None,
            0f);
    }

    private static void DrawShipCamTelemetry(
        SpriteBatch spriteBatch,
        SpriteFont font,
        CameraController camera,
        ShipController ship,
        OrbitTelemetry telemetry,
        Viewport viewport)
    {
        Vector2 screenCenter = new(viewport.Width * 0.5f, viewport.Height * 0.5f);
        Vector2 shipScreen = camera.WorldToScreen(ship.Position, screenCenter);
        float yOffset = MathF.Max(34f, SimConstants.ShipWorldHeight * 0.5f * camera.Zoom + 14f);

        string text = $"Speed: {telemetry.Speed:0.0} m/s   Alt: {telemetry.Altitude:0.0} m";
        const float scale = 0.8f;
        Vector2 size = font.MeasureString(text) * scale;
        Vector2 drawPos = new(shipScreen.X - size.X * 0.5f, shipScreen.Y + yOffset);
        spriteBatch.DrawString(font, text, drawPos, Color.White * 0.95f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private static Rectangle DrawCenteredBanner(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Viewport viewport,
        int y,
        string text,
        Color bgColor,
        Color borderColor,
        Color textColor,
        float alpha = 1f)
    {
        const float scale = 0.95f;
        Vector2 size = font.MeasureString(text) * scale;
        int padX = 24;
        int padY = 12;
        Rectangle banner = new(
            (viewport.Width - (int)size.X) / 2 - padX,
            y,
            (int)size.X + padX * 2,
            (int)size.Y + padY * 2);

        spriteBatch.Draw(pixel, banner, bgColor * (0.88f * alpha));
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, banner, borderColor * (0.9f * alpha), 2f);
        spriteBatch.DrawString(
            font,
            text,
            new Vector2(banner.X + padX, banner.Y + padY),
            textColor * alpha,
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            0f);
        return banner;
    }

    private static void DrawMapLabel(
        SpriteBatch spriteBatch,
        SpriteFont font,
        CameraController camera,
        Vector2 worldPos,
        float worldRadius,
        float minOffsetPx,
        string label,
        Color color,
        Vector2 screenCenter,
        Viewport viewport)
    {
        Vector2 screenPos = camera.WorldToScreen(worldPos, screenCenter);
        if (screenPos.X < -60f || screenPos.X > viewport.Width + 60f ||
            screenPos.Y < -60f || screenPos.Y > viewport.Height + 60f)
            return;

        const float scale = 0.72f;
        Vector2 size = font.MeasureString(label) * scale;
        float yOffset = MathF.Max(minOffsetPx, worldRadius * camera.Zoom + 6f);
        Vector2 drawPos = new(screenPos.X - size.X * 0.5f, screenPos.Y + yOffset);
        spriteBatch.DrawString(font, label, drawPos, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private static void DrawOffscreenShipIndicator(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        CameraController camera,
        Vector2 shipWorldPos,
        Vector2 screenCenter,
        Viewport viewport)
    {
        Vector2 shipScreen = camera.WorldToScreen(shipWorldPos, screenCenter);
        if (shipScreen.X >= 14f && shipScreen.X <= viewport.Width - 14f &&
            shipScreen.Y >= 14f && shipScreen.Y <= viewport.Height - 14f)
            return;

        Vector2 delta = shipScreen - screenCenter;
        if (delta.LengthSquared() < 1e-4f)
            return;

        Vector2 dir = Vector2.Normalize(delta);
        const float margin = 40f;
        float minX = margin;
        float maxX = viewport.Width - margin;
        float minY = margin;
        float maxY = viewport.Height - margin - 32f;

        float tx = dir.X > 1e-5f ? (maxX - screenCenter.X) / dir.X : dir.X < -1e-5f ? (minX - screenCenter.X) / dir.X : float.PositiveInfinity;
        float ty = dir.Y > 1e-5f ? (maxY - screenCenter.Y) / dir.Y : dir.Y < -1e-5f ? (minY - screenCenter.Y) / dir.Y : float.PositiveInfinity;
        float t = MathF.Min(tx, ty);

        Vector2 tip = screenCenter + dir * t;
        Vector2 tail = tip - dir * 24f;
        Color color = new(110, 225, 255);

        DrawPrimitives.DrawArrow(spriteBatch, pixel, tail, tip, color, 2.5f, 10f);

        const float labelScale = 0.72f;
        Vector2 labelSize = font.MeasureString("Ship") * labelScale;
        Vector2 labelPos = tail - dir * 18f - labelSize * 0.5f;
        labelPos.X = Math.Clamp(labelPos.X, 12f, viewport.Width - labelSize.X - 12f);
        labelPos.Y = Math.Clamp(labelPos.Y, 12f, viewport.Height - labelSize.Y - 44f);
        spriteBatch.DrawString(font, "Ship", labelPos, color, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);
    }
}
