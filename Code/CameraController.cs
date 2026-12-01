using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal enum CameraMode
{
    Flight,
    CloseShip,
    PlanetaryMap,
    SolarMap
}

internal sealed class CameraController
{
    private Vector2 _transitionOffset;
    private CelestialBody _planetaryFocusBody;
    private float _mapZoomMultiplier = 1f;
    private float _uprightRotation;
    private float _rotationTransitionOffset;
    private bool _wasLanded = true;
    private bool _wasStableOrbit;

    public Vector2 Position { get; private set; }
    public float Zoom { get; private set; }
    public float Rotation { get; private set; }
    public bool IsUprightView { get; private set; } = true;
    public string OrientationBannerText { get; private set; } = string.Empty;
    public float OrientationBannerTimer { get; private set; }
    public CameraMode Mode { get; private set; } = CameraMode.Flight;
    public bool IsMapMode => Mode is CameraMode.PlanetaryMap or CameraMode.SolarMap;

    public void Reset(Vector2 shipPos, float shipRotation, CelestialBody earth)
    {
        Mode = CameraMode.Flight;
        _transitionOffset = Vector2.Zero;
        _planetaryFocusBody = earth;
        _mapZoomMultiplier = 1f;
        IsUprightView = true;
        _uprightRotation = -shipRotation;
        _rotationTransitionOffset = 0f;
        Rotation = _uprightRotation;
        _wasLanded = true;
        _wasStableOrbit = false;
        OrientationBannerText = string.Empty;
        OrientationBannerTimer = 0f;
        Position = shipPos;
        Zoom = SimConstants.LandedZoom;
    }

    public void SwitchMode(CameraMode newMode, ShipController ship, SolarSystemSetup world)
    {
        if (Mode == newMode)
            return;

        bool wasMapMode = IsMapMode;
        Mode = newMode;
        _mapZoomMultiplier = 1f;
        _transitionOffset = Position - GetTargetPosition(newMode, ship, world);
        if (wasMapMode != IsMapMode)
        {
            if (!IsMapMode && IsUprightView)
                _uprightRotation = ComputeUprightRotation(ship, ship.GetFocusBody(world.Bodies, world.Sun));
            float nextTargetRot = (!IsMapMode && IsUprightView) ? _uprightRotation : 0f;
            _rotationTransitionOffset = SimConstants.WrapAngle(Rotation - nextTargetRot);
        }
    }

    public void ToggleOrientationView(ShipController ship, SolarSystemSetup world)
    {
        IsUprightView = !IsUprightView;
        if (IsUprightView)
        {
            var focusPrimary = ship.GetFocusBody(world.Bodies, world.Sun);
            _uprightRotation = ComputeUprightRotation(ship, focusPrimary);
        }

        if (!IsMapMode)
        {
            float nextTargetRot = IsUprightView ? _uprightRotation : 0f;
            _rotationTransitionOffset = SimConstants.WrapAngle(Rotation - nextTargetRot);
        }

        OrientationBannerText = IsUprightView ? "UPRIGHT VIEW" : "ABSOLUTE VIEW";
        OrientationBannerTimer = 2.0f;
    }

    private static float ComputeUprightRotation(ShipController ship, CelestialBody primary)
    {
        Vec2d relPos = ship.PositionD - primary.PositionD;
        if (relPos.LengthSquared() < 1e-4)
            return -ship.Rotation;

        return -MathF.Atan2((float)relPos.X, -(float)relPos.Y);
    }

    public void AdjustMapZoom(float direction, float dt)
    {
        if (!IsMapMode || MathF.Abs(direction) < 1e-4f)
            return;

        float minMultiplier = Mode == CameraMode.SolarMap ? 0.15f / 1.1f : 0.15f;
        _mapZoomMultiplier = Math.Clamp(_mapZoomMultiplier * MathF.Exp(direction * 1.6f * dt), minMultiplier, 25f);
    }

    public void Update(float dt, Viewport viewport, ShipController ship, SolarSystemSetup world)
    {
        float minDim = MathF.Min(viewport.Width, viewport.Height);
        Vector2 targetPos = GetTargetPosition(Mode, ship, world);
        float targetZoom;

        switch (Mode)
        {
            case CameraMode.SolarMap:
                targetZoom = (minDim / (2f * (SimConstants.PlutoOrbitRadius + world.Pluto.SoiRadius + 15000f))) * _mapZoomMultiplier;
                break;

            case CameraMode.PlanetaryMap:
                var focus = ship.GetFocusBody(world.Bodies, world.Sun);
                if (_planetaryFocusBody != focus)
                {
                    _planetaryFocusBody = focus;
                    _transitionOffset = Position - targetPos;
                }

                float shipDist = (ship.Position - focus.Position).Length();
                float extent = focus == world.Earth
                    ? SimConstants.MoonOrbitRadius + SimConstants.MoonRadius + 2500f
                    : focus == world.Jupiter
                        ? SimConstants.CallistoOrbitRadius + SimConstants.CallistoRadius + 12000f
                        : focus == world.Sun
                            ? MathF.Max(SimConstants.PlutoOrbitRadius + world.Pluto.SoiRadius + 15000f, shipDist * 1.25f)
                            : MathF.Max(focus.SoiRadius + 600f, shipDist * 1.35f);
                targetZoom = (minDim / (2f * extent)) * _mapZoomMultiplier;
                break;

            case CameraMode.CloseShip:
                targetZoom = Math.Max(SimConstants.CloseShipZoom, ComputeFlightZoom(ship, world) * 1.4f);
                break;

            default:
                targetZoom = ComputeFlightZoom(ship, world);
                break;
        }

        if (OrientationBannerTimer > 0f)
            OrientationBannerTimer = MathF.Max(0f, OrientationBannerTimer - dt);

        bool isLanded = ship.LandedBody != null;
        var focusPrimary = ship.GetFocusBody(world.Bodies, world.Sun);
        bool isStableOrbit = !isLanded && OrbitPredictor.ComputeTelemetry(ship, focusPrimary).IsStableOrbit;

        bool nextUpright = IsUprightView;
        if (isLanded && !_wasLanded)
            nextUpright = true;
        else if (isStableOrbit && !_wasStableOrbit && IsUprightView)
            nextUpright = false;

        _wasLanded = isLanded;
        _wasStableOrbit = isStableOrbit;

        if (IsUprightView)
            _uprightRotation = ComputeUprightRotation(ship, focusPrimary);

        if (nextUpright != IsUprightView)
        {
            IsUprightView = nextUpright;
            if (!IsMapMode)
            {
                float nextTargetRot = IsUprightView ? _uprightRotation : 0f;
                _rotationTransitionOffset = SimConstants.WrapAngle(Rotation - nextTargetRot);
            }
            OrientationBannerText = IsUprightView ? "UPRIGHT VIEW" : "ABSOLUTE VIEW";
            OrientationBannerTimer = 2.0f;
        }

        float blend = 1f - MathF.Exp(-SimConstants.CameraSmoothRate * dt);
        _transitionOffset *= 1f - blend;
        Position = targetPos + _transitionOffset;
        Zoom = MathHelper.Lerp(Zoom, targetZoom, blend);

        float targetRotation = (!IsMapMode && IsUprightView) ? _uprightRotation : 0f;
        _rotationTransitionOffset *= 1f - blend;
        if (MathF.Abs(_rotationTransitionOffset) < 0.002f)
            _rotationTransitionOffset = 0f;
        Rotation = SimConstants.WrapAngle(targetRotation + _rotationTransitionOffset);
    }

    private static float ComputeFlightZoom(ShipController ship, SolarSystemSetup world)
    {
        var primary = ship.GetFocusBody(world.Bodies, world.Sun);
        float speed = (ship.Velocity - primary.Velocity).Length();
        return Math.Clamp(
            SimConstants.LandedZoom / (1f + speed * SimConstants.SpeedZoomFactor),
            SimConstants.MinFlightZoom,
            SimConstants.LandedZoom);
    }

    public Matrix GetTransform(Vector2 screenCenter) =>
        Matrix.CreateTranslation(-Position.X, -Position.Y, 0f) *
        Matrix.CreateRotationZ(Rotation) *
        Matrix.CreateScale(Zoom, Zoom, 1f) *
        Matrix.CreateTranslation(screenCenter.X, screenCenter.Y, 0f);

    public Vector2 WorldToScreen(Vector2 worldPos, Vector2 screenCenter)
    {
        Vector2 rel = (worldPos - Position) * Zoom;
        if (MathF.Abs(Rotation) > 1e-5f)
        {
            float cos = MathF.Cos(Rotation);
            float sin = MathF.Sin(Rotation);
            rel = new Vector2(rel.X * cos - rel.Y * sin, rel.X * sin + rel.Y * cos);
        }
        return rel + screenCenter;
    }

    private static Vector2 GetTargetPosition(CameraMode mode, ShipController ship, SolarSystemSetup world) => mode switch
    {
        CameraMode.SolarMap => world.Sun.Position,
        CameraMode.PlanetaryMap => ship.GetFocusBody(world.Bodies, world.Sun) == world.Sun
            ? ship.Position
            : ship.GetFocusBody(world.Bodies, world.Sun).Position,
        _ => ship.Position
    };
}
