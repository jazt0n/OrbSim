using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace OrbSim;

public class OrbSim : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private SpriteFont _hudFont;
    private SpriteFont _titleFont;
    private Texture2D _pixel;
    private Texture2D _atmosphereTexture;
    private Texture2D _marsAtmosphereTexture;
    private Texture2D _venusAtmosphereTexture;
    private Texture2D _jupiterAtmosphereTexture;
    private Texture2D _sunCoronaTexture;
    private Texture2D _rcsPuffTexture;
    private BasicEffect _groundEffect;
    private VertexPositionColor[] _groundCircleVertices;

    private SolarSystemSetup _world;
    private readonly ShipController _ship = new();
    private readonly OrbitPredictor _orbitPredictor = new();
    private readonly CameraController _camera = new();
    private readonly EffectsManager _effects = new();
    private readonly HudRenderer _hud = new();
    private readonly MenuController _menu = new();

    private int _timeWarp = 1;
    private double _missionElapsedSeconds;
    private bool _hasLaunched;
    private CelestialBody _lastPrimaryBody;
    private string _soiBannerText = string.Empty;
    private float _soiBannerTimer;
    private bool _mysterySignalTriggered;
    private float _mysteryBannerTimer;
    private float _mHoldTime;
    private bool _mHoldTriggered;
    private int _rcsBurstSign;
    private float _rcsBurstTimer;
    private int _rcsCounterSign;
    private float _rcsCounterTimer;
    private int _manualTurnSign;
    private int _prevTurnSign;
    private bool _wasHeatThreshold;
    private int _windowedWidth = 1600;
    private int _windowedHeight = 900;
    private KeyboardState _prevKeyboard;
    private MouseState _prevMouse;

    public OrbSim()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1600,
            PreferredBackBufferHeight = 900
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "OrbSim";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _hudFont = Content.Load<SpriteFont>("HudFont");
        _titleFont = Content.Load<SpriteFont>("TitleFont");

        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
        _atmosphereTexture = EffectsManager.CreateRadialGlowTexture(
            GraphicsDevice,
            512,
            SimConstants.EarthRadius / SimConstants.AtmosphereRadius,
            new Color(85, 170, 255),
            0.45f,
            2.2f);
        _marsAtmosphereTexture = EffectsManager.CreateRadialGlowTexture(
            GraphicsDevice,
            512,
            SimConstants.MarsRadius / SimConstants.MarsAtmosphereRadius,
            new Color(225, 135, 85),
            0.28f,
            2.4f);
        _venusAtmosphereTexture = EffectsManager.CreateRadialGlowTexture(
            GraphicsDevice,
            512,
            SimConstants.VenusRadius / SimConstants.VenusAtmosphereRadius,
            new Color(235, 205, 130),
            0.55f,
            1.9f);
        _jupiterAtmosphereTexture = EffectsManager.CreateRadialGlowTexture(
            GraphicsDevice,
            512,
            SimConstants.JupiterRadius / SimConstants.JupiterAtmosphereRadius,
            new Color(225, 165, 105),
            0.55f,
            1.9f);
        _sunCoronaTexture = EffectsManager.CreateRadialGlowTexture(
            GraphicsDevice,
            512,
            SimConstants.SunRadius / SimConstants.SunCoronaRadius,
            new Color(255, 200, 75),
            0.55f,
            2.0f);
        _rcsPuffTexture = EffectsManager.CreateRadialGlowTexture(
            GraphicsDevice,
            32,
            0.2f,
            Color.White,
            0.95f,
            1.8f);

        _groundEffect = new BasicEffect(GraphicsDevice) { VertexColorEnabled = true };
        _groundCircleVertices = new VertexPositionColor[SimConstants.GroundCircleSegments * 3];

        _world = SolarSystemSetup.Create(GraphicsDevice);
        _ship.Initialize(SolarSystemSetup.LoadSpriteAsset(GraphicsDevice, "Assets/ship.png", SimConstants.ShipWorldHeight, useHeightAsExtent: true));

        ResetSimulation();
    }

    private void ResetSimulation()
    {
        _world.ResetPositions();
        _ship.Reset(_world.Earth);
        _effects.ClearExplosion();
        _camera.Reset(_ship.Position, _ship.Rotation, _world.Earth);
        _timeWarp = 1;
        _missionElapsedSeconds = 0.0;
        _hasLaunched = false;
        _lastPrimaryBody = _world.Earth;
        _soiBannerText = string.Empty;
        _soiBannerTimer = 0f;
        _mysterySignalTriggered = false;
        _mysteryBannerTimer = 0f;
        _mHoldTime = 0f;
        _mHoldTriggered = false;
        _rcsBurstSign = 0;
        _rcsBurstTimer = 0f;
        _rcsCounterSign = 0;
        _rcsCounterTimer = 0f;
        _manualTurnSign = 0;
        _prevTurnSign = 0;
        _wasHeatThreshold = false;
        _menu.ResetForGameplay();
        _orbitPredictor.Update(_ship, _world);
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();

        if (IsKeyPressed(keyboard, Keys.F11))
            ToggleFullscreen();

        float dt = MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        if (dt <= 0f)
            return;

        switch (_menu.ScreenState)
        {
            case GameScreenState.StartMenu:
                _menu.UpdateStartMenu(dt, GraphicsDevice.Viewport, _titleFont, keyboard, _prevKeyboard, mouse, _prevMouse, Exit);
                FinishUpdate(keyboard, mouse, gameTime);
                return;

            case GameScreenState.FadingToBlack:
                _menu.UpdateFadeToBlack(dt);
                FinishUpdate(keyboard, mouse, gameTime);
                return;

            case GameScreenState.ShowingFullscreenNotice:
                _menu.UpdateFullscreenNotice(dt);
                FinishUpdate(keyboard, mouse, gameTime);
                return;

            case GameScreenState.FadingNoticeToBlack:
                _menu.UpdateFadeNoticeToBlack(dt, ResetSimulation);
                FinishUpdate(keyboard, mouse, gameTime);
                return;

            case GameScreenState.FadingInToGame:
                _menu.UpdateFadeInToGame(dt);
                _ship.IsThrusting = false;
                StepSimulation(dt);
                FinishUpdate(keyboard, mouse, gameTime);
                return;
        }

        if (_menu.IsGameOver)
        {
            CelestialBody.AdvanceAll(_world.Bodies, dt);
            if (_effects.HasActiveCrashSite)
                _ship.PositionD = Vec2d.FromVector2(_effects.CrashWorldPosition);
            _effects.UpdateExplosion(dt);
            _camera.Update(dt, GraphicsDevice.Viewport, _ship, _world);
            _menu.UpdateGameOverMenu(GraphicsDevice.Viewport, keyboard, _prevKeyboard, mouse, _prevMouse, ResetSimulation);
            FinishUpdate(keyboard, mouse, gameTime);
            return;
        }

        if (IsKeyPressed(keyboard, Keys.Escape) || GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            if (_menu.IsResetConfirmOpen)
                _menu.CloseResetConfirm();
            else
                _menu.TogglePauseMenu();
            FinishUpdate(keyboard, mouse, gameTime);
            return;
        }

        if (_menu.IsResetConfirmOpen)
        {
            _menu.UpdateResetConfirmMenu(GraphicsDevice.Viewport, keyboard, _prevKeyboard, mouse, _prevMouse, ResetSimulation);
            FinishUpdate(keyboard, mouse, gameTime);
            return;
        }

        if (_menu.IsPauseMenuOpen)
        {
            _menu.UpdatePauseMenu(GraphicsDevice.Viewport, _hudFont, keyboard, _prevKeyboard, mouse, _prevMouse, Exit);
            FinishUpdate(keyboard, mouse, gameTime);
            return;
        }

        HandleGameplayInput(keyboard, mouse, dt);
        StepSimulation(dt * _timeWarp, dt);
        FinishUpdate(keyboard, mouse, gameTime);
    }

    private void FinishUpdate(KeyboardState keyboard, MouseState mouse, GameTime gameTime)
    {
        _prevKeyboard = keyboard;
        _prevMouse = mouse;
        base.Update(gameTime);
    }

    private void HandleGameplayInput(KeyboardState keyboard, MouseState mouse, float dt)
    {
        HandleMapKeyInput(keyboard, dt);

        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            HudRenderer.GetAttitudeHoldButtonRects(GraphicsDevice.Viewport, out Rectangle progradeRect, out Rectangle retrogradeRect, out Rectangle circularizeRect);
            if (HudRenderer.IsPointInCircle(mouse.Position, progradeRect))
                ToggleAttitudeHold(AttitudeHoldMode.Prograde);
            else if (HudRenderer.IsPointInCircle(mouse.Position, retrogradeRect))
                ToggleAttitudeHold(AttitudeHoldMode.Retrograde);
            else if (HudRenderer.IsPointInCircle(mouse.Position, circularizeRect))
                ToggleAutoCircularize();
        }

        if (IsKeyPressed(keyboard, Keys.Z))
            ToggleAttitudeHold(AttitudeHoldMode.Prograde);
        else if (IsKeyPressed(keyboard, Keys.X))
            ToggleAttitudeHold(AttitudeHoldMode.Retrograde);

        if (IsKeyPressed(keyboard, Keys.N))
        {
            _camera.SwitchMode(_camera.Mode == CameraMode.CloseShip ? CameraMode.Flight : CameraMode.CloseShip, _ship, _world);
        }

        if (IsKeyPressed(keyboard, Keys.V))
        {
            _camera.ToggleOrientationView(_ship, _world);
        }

        if (_camera.IsMapMode)
        {
            float mapZoomDir = 0f;
            if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.OemPlus) || keyboard.IsKeyDown(Keys.Add))
                mapZoomDir += 1f;
            if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.OemMinus) || keyboard.IsKeyDown(Keys.Subtract))
                mapZoomDir -= 1f;

            if (mapZoomDir != 0f)
                _camera.AdjustMapZoom(mapZoomDir, dt);
        }

        bool timewarpLocked = _ship.Heat >= SimConstants.MaxHeat * 0.01f || _ship.IsThrusting;
        if (timewarpLocked)
            _timeWarp = 1;
        else if (IsKeyPressed(keyboard, Keys.D1) || IsKeyPressed(keyboard, Keys.NumPad1))
            _timeWarp = 1;
        else if (IsKeyPressed(keyboard, Keys.D2) || IsKeyPressed(keyboard, Keys.NumPad2))
            _timeWarp = 4;
        else if (IsKeyPressed(keyboard, Keys.D3) || IsKeyPressed(keyboard, Keys.NumPad3))
            _timeWarp = 16;
        else if (IsKeyPressed(keyboard, Keys.D4) || IsKeyPressed(keyboard, Keys.NumPad4))
            _timeWarp = 128;
        else if (IsKeyPressed(keyboard, Keys.D5) || IsKeyPressed(keyboard, Keys.NumPad5))
            _timeWarp = 512;

        if (IsKeyPressed(keyboard, Keys.R))
        {
            _menu.OpenResetConfirm();
            return;
        }

        if (IsKeyPressed(keyboard, Keys.C))
            ToggleAutoCircularize();

        bool canRotate = _ship.CanRotate(_world.Bodies, _world.Sun);
        bool manualTurn = canRotate && (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.D));
        _manualTurnSign = 0;
        bool manualThrust = keyboard.IsKeyDown(Keys.Space);
        if (manualTurn)
            _ship.AttitudeHold = AttitudeHoldMode.None;
        if (manualTurn || manualThrust)
            _ship.IsAutoCircularizing = false;

        if (canRotate)
        {
            if (keyboard.IsKeyDown(Keys.A))
            {
                _ship.Rotation -= SimConstants.ShipTurnSpeed * dt;
                _manualTurnSign -= 1;
            }
            if (keyboard.IsKeyDown(Keys.D))
            {
                _ship.Rotation += SimConstants.ShipTurnSpeed * dt;
                _manualTurnSign += 1;
            }
        }

        if (_ship.IsAutoCircularizing)
        {
            _timeWarp = 1;
            _ship.UpdateAutoCircularize(dt, _world.Bodies, _world.Sun);
        }
        else
        {
            _ship.ThrustThrottle = 1f;
            _ship.IsThrusting = manualThrust && _ship.Fuel > 0f;
        }

        if (_ship.IsThrusting)
            _timeWarp = 1;
    }

    private void ToggleAttitudeHold(AttitudeHoldMode mode)
    {
        _ship.AttitudeHold = _ship.AttitudeHold == mode ? AttitudeHoldMode.None : mode;
        _ship.IsAutoCircularizing = false;
    }

    private void ToggleAutoCircularize()
    {
        if (_ship.LandedBody != null || _ship.Fuel <= 0f)
            return;

        _ship.IsAutoCircularizing = !_ship.IsAutoCircularizing;
        if (_ship.IsAutoCircularizing)
        {
            _ship.AttitudeHold = AttitudeHoldMode.None;
            if (_timeWarp > 4)
                _timeWarp = 1;
        }
    }

    private void HandleMapKeyInput(KeyboardState keyboard, float dt)
    {
        if (keyboard.IsKeyDown(Keys.M))
        {
            if (!_prevKeyboard.IsKeyDown(Keys.M))
            {
                _mHoldTime = 0f;
                _mHoldTriggered = false;
            }

            if (_camera.IsMapMode)
            {
                _mHoldTime += dt;
                if (!_mHoldTriggered && _mHoldTime >= SimConstants.MapExitHoldDuration)
                {
                    _mHoldTriggered = true;
                    _camera.SwitchMode(CameraMode.Flight, _ship, _world);
                }
            }
        }
        else if (_prevKeyboard.IsKeyDown(Keys.M))
        {
            if (!_mHoldTriggered)
            {
                var nextMap = _camera.Mode == CameraMode.PlanetaryMap
                    ? CameraMode.SolarMap
                    : CameraMode.PlanetaryMap;
                _camera.SwitchMode(nextMap, _ship, _world);
            }

            _mHoldTime = 0f;
            _mHoldTriggered = false;
        }
    }

    private void StepSimulation(float physicsDt, float? realDt = null)
    {
        float camDt = realDt ?? physicsDt;
        if (!_ship.IsAutoCircularizing)
            _ship.UpdateAttitudeHold(physicsDt, _world.Bodies, _world.Sun);

        int rcsTurnSign = 0;
        if (!_ship.IsThrusting && _ship.LandedBody == null)
        {
            int activeTurnSign = _manualTurnSign != 0 ? _manualTurnSign : _ship.AutopilotTurnSign;
            if (activeTurnSign != _prevTurnSign)
            {
                if (activeTurnSign != 0)
                {
                    _rcsBurstSign = activeTurnSign;
                    _rcsBurstTimer = 0.2f;
                    _rcsCounterTimer = 0f;
                }
                else
                {
                    _rcsBurstTimer = 0f;
                    _rcsCounterSign = -_prevTurnSign;
                    _rcsCounterTimer = 0.2f;
                }
                _prevTurnSign = activeTurnSign;
            }

            if (_rcsBurstTimer > 0f)
            {
                rcsTurnSign = _rcsBurstSign;
                _rcsBurstTimer = MathF.Max(0f, _rcsBurstTimer - camDt);
            }
            else if (_rcsCounterTimer > 0f)
            {
                rcsTurnSign = _rcsCounterSign;
                _rcsCounterTimer = MathF.Max(0f, _rcsCounterTimer - camDt);
            }
        }
        else
        {
            _rcsBurstTimer = 0f;
            _rcsCounterTimer = 0f;
            _prevTurnSign = 0;
        }
        _effects.UpdateRcsPuffs(camDt, _ship, rcsTurnSign);
        _effects.UpdateSolarFlares(camDt);
        _ship.StepPhysics(
            physicsDt,
            _world,
            onExplosion: (body, normal, reason) =>
            {
                _ship.IsThrusting = false;
                _ship.IsAutoCircularizing = false;
                _ship.VelocityD = body.VelocityD;
                _timeWarp = 1;
                _effects.TriggerExplosion(body, _ship.Position, normal);
                _orbitPredictor.Clear();
                _menu.TriggerGameOver(reason);
            },
            onEjected: reason =>
            {
                _ship.IsThrusting = false;
                _ship.IsAutoCircularizing = false;
                _timeWarp = 1;
                _effects.ClearExplosion();
                _orbitPredictor.Clear();
                _menu.TriggerGameOver(reason);
            });

        _ship.UpdateGroundColorTracking(_world);
        if (!_menu.IsGameOver)
        {
            if (_ship.LandedBody == null)
                _hasLaunched = true;
            if (_hasLaunched)
                _missionElapsedSeconds += physicsDt;
        }
        bool isHeatThreshold = _ship.Heat >= SimConstants.MaxHeat * 0.01f;
        if (isHeatThreshold)
        {
            _timeWarp = 1;
            if (!_wasHeatThreshold && _camera.Mode != CameraMode.CloseShip)
                _camera.SwitchMode(CameraMode.CloseShip, _ship, _world);
        }
        _wasHeatThreshold = isHeatThreshold;
        _camera.Update(camDt, GraphicsDevice.Viewport, _ship, _world);
        if (_soiBannerTimer > 0f)
            _soiBannerTimer = MathF.Max(0f, _soiBannerTimer - camDt);
        if (_mysteryBannerTimer > 0f)
            _mysteryBannerTimer = MathF.Max(0f, _mysteryBannerTimer - camDt);

        if (!_menu.IsGameOver)
        {
            var currentPrimary = _ship.GetFocusBody(_world.Bodies, _world.Sun);
            if (_lastPrimaryBody != null && currentPrimary != _lastPrimaryBody)
            {
                bool enteredDeeperSoi = currentPrimary.OrbitParent == _lastPrimaryBody ||
                                       (_lastPrimaryBody == _world.Sun && currentPrimary == _world.Mystery);
                if (enteredDeeperSoi)
                {
                    _timeWarp = 1;
                    _soiBannerText = $"ENTERING {currentPrimary.Name.ToUpperInvariant()} SPHERE OF INFLUENCE";
                    _soiBannerTimer = 3.0f;
                    if (_camera.Mode == CameraMode.SolarMap)
                        _camera.SwitchMode(CameraMode.PlanetaryMap, _ship, _world);
                }
            }
            _lastPrimaryBody = currentPrimary;

            if (!_mysterySignalTriggered &&
                currentPrimary == _world.Mystery &&
                _ship.LandedBody == null &&
                OrbitPredictor.ComputeTelemetry(_ship, _world.Mystery).IsStableOrbit)
            {
                _mysterySignalTriggered = true;
                _mysteryBannerTimer = 12.0f;
            }

            _orbitPredictor.Update(_ship, _world, camDt);
        }
    }

    private bool IsKeyPressed(KeyboardState current, Keys key) =>
        current.IsKeyDown(key) && !_prevKeyboard.IsKeyDown(key);

    protected override void Draw(GameTime gameTime)
    {
        var viewport = GraphicsDevice.Viewport;

        if (_menu.ScreenState is GameScreenState.ShowingFullscreenNotice or GameScreenState.FadingNoticeToBlack)
        {
            GraphicsDevice.Clear(Color.Black);
            const string notice = "This game works best in fullscreen";
            const float noticeScale = 1.35f;
            Vector2 noticeSize = _hudFont.MeasureString(notice) * noticeScale;
            Vector2 noticePos = new((viewport.Width - noticeSize.X) * 0.5f, (viewport.Height - noticeSize.Y) * 0.5f);

            const string subNotice = "Confused about something? Open the Encyclopedia for some hard-hitting facts which might help... probably";
            const float subNoticeScale = noticeScale * 0.66f;
            Vector2 subNoticeSize = _hudFont.MeasureString(subNotice) * subNoticeScale;
            Vector2 subNoticePos = new((viewport.Width - subNoticeSize.X) * 0.5f, noticePos.Y + noticeSize.Y + 14f);

            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Color noticeColor = Color.White * _menu.FullscreenNoticeAlpha;
            _spriteBatch.DrawString(_hudFont, notice, noticePos, noticeColor, 0f, Vector2.Zero, noticeScale, SpriteEffects.None, 0f);
            _spriteBatch.DrawString(_hudFont, subNotice, subNoticePos, noticeColor, 0f, Vector2.Zero, subNoticeScale, SpriteEffects.None, 0f);
            _spriteBatch.End();
            base.Draw(gameTime);
            return;
        }

        if (_menu.ScreenState is GameScreenState.StartMenu or GameScreenState.FadingToBlack)
        {
            GraphicsDevice.Clear(new Color(6, 9, 18));
            _menu.DrawStartMenu(_spriteBatch, _pixel, _hudFont, _titleFont, viewport, _effects, _atmosphereTexture, _world.Earth, _world.Moon, _ship);
            if (_menu.FadeAlpha > 0.001f)
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                _spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.Black * _menu.FadeAlpha);
                _spriteBatch.End();
            }

            base.Draw(gameTime);
            return;
        }

        var (skyTint, skyColor) = _ship.GetSurfaceTintInfo(_world, _camera.IsMapMode);
        GraphicsDevice.Clear(Color.Lerp(new Color(6, 9, 18), skyColor, skyTint));

        Vector2 screenCenter = new(viewport.Width * 0.5f, viewport.Height * 0.5f);
        Matrix cameraTransform = _camera.GetTransform(screenCenter);

        // 1. Fixed background stars (rotated with camera view)
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        _effects.DrawStars(_spriteBatch, _pixel, viewport, 1f - skyTint * 0.9f, _camera.Rotation);
        _spriteBatch.End();

        // 2. Solar corona, Earth atmosphere halo, and celestial body textures
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, cameraTransform);

        _spriteBatch.Draw(
            _sunCoronaTexture,
            _world.Sun.Position,
            null,
            Color.White,
            0f,
            new Vector2(_sunCoronaTexture.Width * 0.5f, _sunCoronaTexture.Height * 0.5f),
            (SimConstants.SunCoronaRadius * 2f) / _sunCoronaTexture.Width,
            SpriteEffects.None,
            0f);

        _effects.DrawSolarEffects(_spriteBatch, _rcsPuffTexture, _world.Sun, (float)gameTime.TotalGameTime.TotalSeconds);
        _effects.DrawCometTail(_spriteBatch, _rcsPuffTexture, _world.Comet, _world.Sun, (float)gameTime.TotalGameTime.TotalSeconds);

        _spriteBatch.Draw(
            _atmosphereTexture,
            _world.Earth.Position,
            null,
            Color.White,
            0f,
            new Vector2(_atmosphereTexture.Width * 0.5f, _atmosphereTexture.Height * 0.5f),
            (SimConstants.AtmosphereRadius * 2f) / _atmosphereTexture.Width,
            SpriteEffects.None,
            0f);

        _spriteBatch.Draw(
            _marsAtmosphereTexture,
            _world.Mars.Position,
            null,
            Color.White,
            0f,
            new Vector2(_marsAtmosphereTexture.Width * 0.5f, _marsAtmosphereTexture.Height * 0.5f),
            (SimConstants.MarsAtmosphereRadius * 2f) / _marsAtmosphereTexture.Width,
            SpriteEffects.None,
            0f);

        _spriteBatch.Draw(
            _venusAtmosphereTexture,
            _world.Venus.Position,
            null,
            Color.White,
            0f,
            new Vector2(_venusAtmosphereTexture.Width * 0.5f, _venusAtmosphereTexture.Height * 0.5f),
            (SimConstants.VenusAtmosphereRadius * 2f) / _venusAtmosphereTexture.Width,
            SpriteEffects.None,
            0f);

        _spriteBatch.Draw(
            _jupiterAtmosphereTexture,
            _world.Jupiter.Position,
            null,
            Color.White,
            0f,
            new Vector2(_jupiterAtmosphereTexture.Width * 0.5f, _jupiterAtmosphereTexture.Height * 0.5f),
            (SimConstants.JupiterAtmosphereRadius * 2f) / _jupiterAtmosphereTexture.Width,
            SpriteEffects.None,
            0f);

        for (int i = 0; i < _world.Bodies.Count; i++)
        {
            var body = _world.Bodies[i];
            if (_ship.GetGroundBlend(body, _camera.IsMapMode) < 0.999f)
                DrawBodyTexture(body);
        }

        _spriteBatch.End();

        // 3. Landing-spot ground circles
        for (int i = 0; i < _world.Bodies.Count; i++)
        {
            var body = _world.Bodies[i];
            float groundBlend = _ship.GetGroundBlend(body, _camera.IsMapMode);
            if (groundBlend > 0.001f)
                DrawGroundCircle(body.Position, body.Radius, _ship.LandingSpotColor * groundBlend, screenCenter);
        }

        // 4. Orbit lines and atmospheric sky tint (drawn underneath the ship)
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        if (skyTint > 0.005f)
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), new Color(55, 145, 255) * (skyTint * 0.16f));

        _hud.DrawMapOverlays(_spriteBatch, _pixel, _hudFont, viewport, screenCenter, _camera, _world, _ship, _menu.IsGameOver);
        if (_ship.LandedBody == null)
            _orbitPredictor.Draw(_spriteBatch, _pixel, _hudFont, _camera, screenCenter, viewport);

        if (_menu.IsGameOver)
            _effects.DrawExplosionRing(_spriteBatch, _pixel, _camera, screenCenter);
        _spriteBatch.End();

        // 5. Ship, flames, and explosion particles (overlaid on top of orbit lines)
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, cameraTransform);

        float elapsed = (float)gameTime.TotalGameTime.TotalSeconds;
        var primary = _ship.GetFocusBody(_world.Bodies, _world.Sun);
        if (!_menu.IsGameOver)
        {
            _effects.DrawReentryFlames(_spriteBatch, _pixel, _ship, primary, elapsed);
            _effects.DrawRcsPuffs(_spriteBatch, _rcsPuffTexture, _ship);
            if (_ship.IsThrusting)
                _effects.DrawExhaustFlame(_spriteBatch, _rcsPuffTexture, _ship, elapsed);

            _spriteBatch.Draw(
                _ship.Sprite.Texture,
                _ship.Position,
                null,
                Color.White,
                _ship.Rotation,
                _ship.Sprite.Origin,
                _ship.Sprite.WorldScale,
                SpriteEffects.None,
                0f);
        }

        _effects.DrawExplosionParticles(_spriteBatch, _rcsPuffTexture);
        _spriteBatch.End();

        // 6. HUD and menus
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        _hud.Draw(_spriteBatch, _pixel, _hudFont, viewport, _ship, _world, _camera, _timeWarp, _missionElapsedSeconds, _orbitPredictor.EncounterBody, _soiBannerText, _soiBannerTimer, _mysteryBannerTimer);

        if (_camera.IsMapMode && _mHoldTime > 0.12f && !_mHoldTriggered)
        {
            float progress = Math.Clamp(_mHoldTime / SimConstants.MapExitHoldDuration, 0f, 1f);
            const int barWidth = 280;
            Rectangle bar = new((viewport.Width - barWidth) / 2, viewport.Height - 36, barWidth, 12);
            const string label = "Returning to Flight Cam...";
            const float labelScale = 0.78f;
            Vector2 labelSize = _hudFont.MeasureString(label) * labelScale;
            _spriteBatch.DrawString(_hudFont, label, new Vector2((viewport.Width - labelSize.X) * 0.5f, bar.Y - labelSize.Y - 6f), new Color(180, 225, 255), 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);
            _spriteBatch.Draw(_pixel, bar, Color.Black * 0.7f);
            _spriteBatch.Draw(_pixel, new Rectangle(bar.X, bar.Y, (int)(bar.Width * progress), bar.Height), new Color(110, 225, 255));
        }

        if (_menu.IsGameOver)
            _menu.DrawGameOver(_spriteBatch, _pixel, _hudFont, viewport);
        else if (_menu.IsResetConfirmOpen)
            _menu.DrawResetConfirm(_spriteBatch, _pixel, _hudFont, viewport);
        else if (_menu.IsPauseMenuOpen)
            _menu.DrawPauseMenu(_spriteBatch, _pixel, _hudFont, viewport);

        if (_menu.FadeAlpha > 0.001f)
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.Black * _menu.FadeAlpha);

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawBodyTexture(CelestialBody body)
    {
        _spriteBatch.Draw(
            body.Sprite.Texture,
            body.Position,
            null,
            Color.White,
            (float)body.RotationAngle,
            body.Sprite.Origin,
            body.Sprite.WorldScale,
            SpriteEffects.None,
            0f);
    }

    private void DrawGroundCircle(Vector2 center, float radius, Color premultipliedColor, Vector2 screenCenter)
    {
        float step = MathF.PI * 2f / SimConstants.GroundCircleSegments;
        for (int i = 0; i < SimConstants.GroundCircleSegments; i++)
        {
            float a0 = i * step;
            float a1 = (i + 1) * step;

            int baseIdx = i * 3;
            _groundCircleVertices[baseIdx] = new VertexPositionColor(Vector3.Zero, premultipliedColor);
            _groundCircleVertices[baseIdx + 1] = new VertexPositionColor(
                new Vector3(MathF.Cos(a0) * radius, MathF.Sin(a0) * radius, 0f),
                premultipliedColor);
            _groundCircleVertices[baseIdx + 2] = new VertexPositionColor(
                new Vector3(MathF.Cos(a1) * radius, MathF.Sin(a1) * radius, 0f),
                premultipliedColor);
        }

        Vector2 relativeCenter = center - _camera.Position;
        _groundEffect.World = Matrix.CreateTranslation(relativeCenter.X, relativeCenter.Y, 0f);
        _groundEffect.View =
            Matrix.CreateRotationZ(_camera.Rotation) *
            Matrix.CreateScale(_camera.Zoom, _camera.Zoom, 1f) *
            Matrix.CreateTranslation(screenCenter.X, screenCenter.Y, 0f);
        _groundEffect.Projection = Matrix.CreateOrthographicOffCenter(
            0f, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, 0f, -1f, 1f);

        GraphicsDevice.BlendState = BlendState.AlphaBlend;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        GraphicsDevice.DepthStencilState = DepthStencilState.None;

        foreach (var pass in _groundEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, _groundCircleVertices, 0, SimConstants.GroundCircleSegments);
        }
    }

    private void ToggleFullscreen()
    {
        if (!_graphics.IsFullScreen)
        {
            if (Window.ClientBounds.Width > 0 && Window.ClientBounds.Height > 0)
            {
                _windowedWidth = Window.ClientBounds.Width;
                _windowedHeight = Window.ClientBounds.Height;
            }

            var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _graphics.PreferredBackBufferWidth = display.Width;
            _graphics.PreferredBackBufferHeight = display.Height;
            _graphics.IsFullScreen = true;
        }
        else
        {
            _graphics.IsFullScreen = false;
            _graphics.PreferredBackBufferWidth = _windowedWidth;
            _graphics.PreferredBackBufferHeight = _windowedHeight;
        }

        _graphics.ApplyChanges();
    }
}
