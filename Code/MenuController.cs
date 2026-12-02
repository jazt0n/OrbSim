using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace OrbSim;

internal enum GameScreenState
{
    StartMenu,
    FadingToBlack,
    ShowingFullscreenNotice,
    FadingNoticeToBlack,
    FadingInToGame,
    Playing
}

internal sealed class MenuController
{
    private static readonly string[] StartMenuItems = ["Start", "Quit"];
    private static readonly string[] PauseMenuItems = ["Resume", "Controls", "Encyclopedia", "Return to Main Menu"];
    private static readonly string[] ResetConfirmItems = ["Reset", "Cancel"];
    private static readonly string[] GameOverItems = ["Retry", "Main Menu"];
    private static readonly (string Key, string Action)[] ControlEntries =
    [
        ("SPACE", "Fire Engine"),
        ("A / D", "Rotate Left / Right"),
        ("C", "Auto-Circularize Orbit"),
        ("Z", "Hold Prograde"),
        ("X", "Hold Retrograde"),
        ("N", "Zoom In on Ship"),
        ("V", "Toggle Upright / Absolute View"),
        ("M", "Toggle Map (Hold 0.5s: Exit Map)"),
        ("UP / DOWN, + / -", "Zoom In / Out (Map View)"),
        ("1 - 5", "Timewarp"),
        ("R", "Reset to Launchpad"),
        ("F11", "Toggle Fullscreen")
    ];

    private int _startMenuSelectedIndex;
    private int _pauseSelectedIndex;
    private int _resetConfirmSelectedIndex;
    private int _gameOverSelectedIndex;
    private float _startMenuEarthAngle;
    private float _startMenuShipAngle = -0.38f;
    private float _fullscreenNoticeTimer;
    private readonly EncyclopediaMenu _encyclopedia = new();

    public GameScreenState ScreenState { get; private set; } = GameScreenState.StartMenu;
    public float FadeAlpha { get; private set; }
    public float FullscreenNoticeAlpha { get; private set; }
    public bool IsPauseMenuOpen { get; private set; }
    public bool IsShowingControls { get; private set; }
    public bool IsShowingEncyclopedia { get; private set; }
    public bool IsResetConfirmOpen { get; private set; }
    public bool IsGameOver { get; private set; }
    public string GameOverReason { get; private set; } = string.Empty;

    public void ResetForGameplay()
    {
        IsPauseMenuOpen = false;
        IsShowingControls = false;
        IsShowingEncyclopedia = false;
        _encyclopedia.Reset();
        IsResetConfirmOpen = false;
        _pauseSelectedIndex = 0;
        _resetConfirmSelectedIndex = 0;
        IsGameOver = false;
        GameOverReason = string.Empty;
        _gameOverSelectedIndex = 0;
    }

    public void OpenResetConfirm()
    {
        IsResetConfirmOpen = true;
        _resetConfirmSelectedIndex = 0;
    }

    public void CloseResetConfirm()
    {
        IsResetConfirmOpen = false;
    }

    public void ReturnToStartMenu()
    {
        IsPauseMenuOpen = false;
        IsShowingControls = false;
        IsShowingEncyclopedia = false;
        _encyclopedia.Reset();
        IsResetConfirmOpen = false;
        IsGameOver = false;
        GameOverReason = string.Empty;
        ScreenState = GameScreenState.StartMenu;
        _startMenuSelectedIndex = 0;
        FadeAlpha = 0f;
    }

    public void TriggerGameOver(string reason)
    {
        IsGameOver = true;
        GameOverReason = reason;
        _gameOverSelectedIndex = 0;
    }

    public void TogglePauseMenu()
    {
        if (IsPauseMenuOpen && (IsShowingControls || IsShowingEncyclopedia))
        {
            IsShowingControls = false;
            IsShowingEncyclopedia = false;
        }
        else
        {
            IsPauseMenuOpen = !IsPauseMenuOpen;
            IsShowingControls = false;
            IsShowingEncyclopedia = false;
        }
    }

    public void UpdateStartMenu(
        float dt,
        Viewport viewport,
        SpriteFont titleFont,
        KeyboardState keyboard,
        KeyboardState prevKeyboard,
        MouseState mouse,
        MouseState prevMouse,
        Action onExit)
    {
        AdvanceStartMenuBackground(dt);

        if (IsKeyPressed(keyboard, prevKeyboard, Keys.Escape) ||
            GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            onExit();
            return;
        }

        UpdateSelectableList(
            StartMenuItems.Length,
            i => GetStartMenuItemRect(viewport, titleFont, i),
            ref _startMenuSelectedIndex,
            keyboard,
            prevKeyboard,
            mouse,
            prevMouse,
            idx =>
            {
                if (idx == 0)
                {
                    ScreenState = GameScreenState.FadingToBlack;
                    FadeAlpha = 0f;
                }
                else
                {
                    onExit();
                }
            });
    }

    private void AdvanceStartMenuBackground(float dt)
    {
        _startMenuEarthAngle += 0.015f * dt;
        _startMenuShipAngle += 0.16f * dt;
        if (_startMenuShipAngle > 0.25f)
            _startMenuShipAngle = -2.1f;
    }

    public bool UpdateFadeToBlack(float dt)
    {
        AdvanceStartMenuBackground(dt);
        FadeAlpha = MathF.Min(1f, FadeAlpha + dt / SimConstants.FadeDuration);
        if (FadeAlpha >= 1f)
        {
            FadeAlpha = 1f;
            FullscreenNoticeAlpha = 1f;
            _fullscreenNoticeTimer = 2.0f;
            ScreenState = GameScreenState.ShowingFullscreenNotice;
            return true;
        }
        return false;
    }

    public void UpdateFullscreenNotice(float dt)
    {
        _fullscreenNoticeTimer -= dt;
        if (_fullscreenNoticeTimer <= 0f)
        {
            _fullscreenNoticeTimer = 0f;
            ScreenState = GameScreenState.FadingNoticeToBlack;
        }
    }

    public void UpdateFadeNoticeToBlack(float dt, Action onFadeBlackComplete)
    {
        FullscreenNoticeAlpha = MathF.Max(0f, FullscreenNoticeAlpha - dt / SimConstants.FadeDuration);
        if (FullscreenNoticeAlpha <= 0f)
        {
            FullscreenNoticeAlpha = 0f;
            onFadeBlackComplete();
            FadeAlpha = 1f;
            ScreenState = GameScreenState.FadingInToGame;
        }
    }

    public void UpdateFadeInToGame(float dt)
    {
        FadeAlpha = MathF.Max(0f, FadeAlpha - dt / SimConstants.FadeDuration);
        if (FadeAlpha <= 0f)
        {
            FadeAlpha = 0f;
            ScreenState = GameScreenState.Playing;
        }
    }

    public void UpdatePauseMenu(
        Viewport viewport,
        SpriteFont font,
        KeyboardState keyboard,
        KeyboardState prevKeyboard,
        MouseState mouse,
        MouseState prevMouse,
        Action onExit)
    {
        var layout = GetPauseLayout(viewport);

        if (IsShowingEncyclopedia)
        {
            if (_encyclopedia.Update(layout, GetPauseControlsBackRect(layout), font, keyboard, prevKeyboard, mouse, prevMouse))
                IsShowingEncyclopedia = false;
            return;
        }

        if (IsShowingControls)
        {
            Rectangle backRect = GetPauseControlsBackRect(layout);
            bool clickedBack = mouse.LeftButton == ButtonState.Pressed &&
                               prevMouse.LeftButton == ButtonState.Released &&
                               backRect.Contains(mouse.Position);

            if (clickedBack || IsKeyPressed(keyboard, prevKeyboard, Keys.Enter) || IsKeyPressed(keyboard, prevKeyboard, Keys.Space))
                IsShowingControls = false;
            return;
        }

        UpdateSelectableList(
            PauseMenuItems.Length,
            i => GetPauseItemRect(layout, i),
            ref _pauseSelectedIndex,
            keyboard,
            prevKeyboard,
            mouse,
            prevMouse,
            idx =>
            {
                switch (idx)
                {
                    case 0:
                        IsPauseMenuOpen = false;
                        break;
                    case 1:
                        IsShowingControls = true;
                        break;
                    case 2:
                        _encyclopedia.Reset();
                        IsShowingEncyclopedia = true;
                        break;
                    case 3:
                        ReturnToStartMenu();
                        break;
                }
            });
    }

    public void UpdateResetConfirmMenu(
        Viewport viewport,
        KeyboardState keyboard,
        KeyboardState prevKeyboard,
        MouseState mouse,
        MouseState prevMouse,
        Action onConfirmReset)
    {
        if (IsKeyPressed(keyboard, prevKeyboard, Keys.Escape))
        {
            IsResetConfirmOpen = false;
            return;
        }

        var panel = GetResetConfirmLayout(viewport);
        UpdateSelectableList(
            ResetConfirmItems.Length,
            i => GetResetConfirmItemRect(panel, i),
            ref _resetConfirmSelectedIndex,
            keyboard,
            prevKeyboard,
            mouse,
            prevMouse,
            idx =>
            {
                IsResetConfirmOpen = false;
                if (idx == 0)
                    onConfirmReset();
            });
    }

    public void UpdateGameOverMenu(
        Viewport viewport,
        KeyboardState keyboard,
        KeyboardState prevKeyboard,
        MouseState mouse,
        MouseState prevMouse,
        Action onRetry)
    {
        if (IsKeyPressed(keyboard, prevKeyboard, Keys.R))
        {
            onRetry();
            return;
        }

        if (IsKeyPressed(keyboard, prevKeyboard, Keys.Escape))
        {
            ReturnToStartMenu();
            return;
        }

        var panel = GetGameOverLayout(viewport);
        UpdateSelectableList(
            GameOverItems.Length,
            i => GetGameOverItemRect(panel, i),
            ref _gameOverSelectedIndex,
            keyboard,
            prevKeyboard,
            mouse,
            prevMouse,
            idx =>
            {
                switch (idx)
                {
                    case 0:
                        onRetry();
                        break;
                    case 1:
                        ReturnToStartMenu();
                        break;
                }
            });
    }

    public void DrawStartMenu(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        SpriteFont titleFont,
        Viewport viewport,
        EffectsManager effects,
        Texture2D atmosphereTexture,
        CelestialBody earth,
        CelestialBody moon,
        ShipController ship)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null);
        effects.DrawStars(spriteBatch, pixel, viewport, 1f);

        // Looming Earth in the bottom-left corner with atmospheric glow, and Moon partially eclipsed behind it
        Vector2 earthCenter = new(viewport.Width * 0.10f, viewport.Height * 1.24f);
        float loomRadius = MathF.Min(viewport.Width, viewport.Height) * 1.12f;
        float loomRatio = loomRadius / SimConstants.EarthRadius;

        Vector2 moonPos = earthCenter + new Vector2(MathF.Cos(-0.82f), MathF.Sin(-0.82f)) * (loomRadius * 1.02f);
        spriteBatch.Draw(
            moon.Sprite.Texture,
            moonPos,
            null,
            Color.White * 0.92f,
            0f,
            moon.Sprite.Origin,
            moon.Sprite.WorldScale * loomRatio * 0.88f,
            SpriteEffects.None,
            0f);

        float atmoScale = (SimConstants.AtmosphereRadius * 2f * loomRatio) / atmosphereTexture.Width;
        spriteBatch.Draw(
            atmosphereTexture,
            earthCenter,
            null,
            Color.White,
            0f,
            new Vector2(atmosphereTexture.Width * 0.5f, atmosphereTexture.Height * 0.5f),
            atmoScale,
            SpriteEffects.None,
            0f);

        spriteBatch.Draw(
            earth.Sprite.Texture,
            earthCenter,
            null,
            Color.White,
            _startMenuEarthAngle,
            earth.Sprite.Origin,
            earth.Sprite.WorldScale * loomRatio,
            SpriteEffects.None,
            0f);

        // Ship in low Earth orbit around the looming Earth (clockwise)
        float leoRadius = loomRadius * 1.09f;
        DrawPrimitives.DrawCircleOutline(spriteBatch, pixel, earthCenter, leoRadius, 128, new Color(110, 225, 255) * 0.18f, 1.5f);
        Vector2 leoShipPos = earthCenter + new Vector2(MathF.Cos(_startMenuShipAngle), MathF.Sin(_startMenuShipAngle)) * leoRadius;
        float leoShipScale = MathF.Max(ship.Sprite.WorldScale * loomRatio * 2.5f, 0.08f);
        spriteBatch.Draw(
            ship.Sprite.Texture,
            leoShipPos,
            null,
            Color.White,
            _startMenuShipAngle + MathF.PI,
            ship.Sprite.Origin,
            leoShipScale,
            SpriteEffects.None,
            0f);

        const float titleScale = 1.5f;
        Vector2 titleSize = titleFont.MeasureString("OrbSim") * titleScale;
        int titleX = Math.Max(40, viewport.Width - (int)titleSize.X - 48);
        const int titleY = 48;
        spriteBatch.DrawString(titleFont, "OrbSim", new Vector2(titleX, titleY), new Color(140, 225, 255), 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

        const string subtitle = "2D Spaceflight Simulator";
        const float subtitleScale = 1.45f;
        Vector2 subtitleSize = font.MeasureString(subtitle) * subtitleScale;
        int subtitleX = Math.Max(40, titleX + (int)((titleSize.X - subtitleSize.X) * 0.5f));
        int subtitleY = titleY + (int)titleSize.Y + 4;
        spriteBatch.DrawString(font, subtitle, new Vector2(subtitleX, subtitleY), new Color(185, 225, 250) * 0.88f, 0f, Vector2.Zero, subtitleScale, SpriteEffects.None, 0f);

        for (int i = 0; i < StartMenuItems.Length; i++)
        {
            Rectangle rect = GetStartMenuItemRect(viewport, titleFont, i);
            bool selected = i == _startMenuSelectedIndex;
            Color fill = selected ? new Color(45, 115, 195) * 0.65f : new Color(14, 22, 38) * 0.85f;
            Color border = selected ? new Color(120, 230, 255) : Color.White * 0.3f;

            spriteBatch.Draw(pixel, rect, fill);
            DrawPrimitives.DrawRectOutline(spriteBatch, pixel, rect, border, selected ? 2.5f : 1.5f);
            const float btnTextScale = 1.725f;
            Vector2 btnTextSize = font.MeasureString(StartMenuItems[i]) * btnTextScale;
            Vector2 btnTextPos = new(rect.X + (rect.Width - btnTextSize.X) * 0.5f, rect.Y + (rect.Height - btnTextSize.Y) * 0.5f);
            spriteBatch.DrawString(font, StartMenuItems[i], btnTextPos, selected ? Color.White : Color.White * 0.8f, 0f, Vector2.Zero, btnTextScale, SpriteEffects.None, 0f);
        }

        const string credit = "Made by Benjamin Watson with Google Antigravity and Gemini Hydrogen";
        const float creditScale = 0.82f;
        Vector2 creditSize = font.MeasureString(credit) * creditScale;
        spriteBatch.DrawString(
            font,
            credit,
            new Vector2(48, viewport.Height - creditSize.Y - 24),
            Color.White * 0.68f,
            0f,
            Vector2.Zero,
            creditScale,
            SpriteEffects.None,
            0f);

        const string version = "v1.2";
        Vector2 versionSize = font.MeasureString(version) * creditScale;
        spriteBatch.DrawString(
            font,
            version,
            new Vector2(viewport.Width - versionSize.X - 48, viewport.Height - versionSize.Y - 24),
            Color.White,
            0f,
            Vector2.Zero,
            creditScale,
            SpriteEffects.None,
            0f);

        spriteBatch.End();
    }

    public void DrawPauseMenu(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport)
    {
        spriteBatch.Draw(pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.Black * 0.55f);

        Rectangle panel = GetPauseLayout(viewport);
        spriteBatch.Draw(pixel, panel, new Color(12, 18, 32) * 0.95f);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, panel, new Color(110, 200, 255) * 0.7f, 2f);

        if (IsShowingEncyclopedia)
        {
            _encyclopedia.Draw(spriteBatch, pixel, font, panel, GetPauseControlsBackRect(panel));
            return;
        }

        if (IsShowingControls)
        {
            const float controlsTitleScale = 1.6f;
            Vector2 controlsTitleSize = font.MeasureString("CONTROLS") * controlsTitleScale;
            spriteBatch.DrawString(font, "CONTROLS", new Vector2(panel.X + (panel.Width - controlsTitleSize.X) * 0.5f, panel.Y + 36), new Color(140, 225, 255), 0f, Vector2.Zero, controlsTitleScale, SpriteEffects.None, 0f);
            const float rowScale = 1.25f;
            for (int i = 0; i < ControlEntries.Length; i++)
            {
                float rowY = panel.Y + 112 + i * 48;
                var (key, action) = ControlEntries[i];
                spriteBatch.DrawString(font, key, new Vector2(panel.X + 48, rowY), new Color(140, 225, 255) * 0.95f, 0f, Vector2.Zero, rowScale, SpriteEffects.None, 0f);
                Vector2 actionSize = font.MeasureString(action) * rowScale;
                spriteBatch.DrawString(font, action, new Vector2(panel.Right - 48 - actionSize.X, rowY), Color.White * 0.88f, 0f, Vector2.Zero, rowScale, SpriteEffects.None, 0f);
            }

            Rectangle backRect = GetPauseControlsBackRect(panel);
            spriteBatch.Draw(pixel, backRect, new Color(55, 130, 210) * 0.45f);
            DrawPrimitives.DrawRectOutline(spriteBatch, pixel, backRect, new Color(110, 225, 255) * 0.85f, 2f);
            const float backScale = 1.36f;
            Vector2 backSize = font.MeasureString("BACK") * backScale;
            Vector2 backPos = new(backRect.X + (backRect.Width - backSize.X) * 0.5f, backRect.Y + (backRect.Height - backSize.Y) * 0.5f);
            spriteBatch.DrawString(font, "BACK", backPos, Color.White, 0f, Vector2.Zero, backScale, SpriteEffects.None, 0f);
            return;
        }

        Vector2 pausedSize = font.MeasureString("PAUSED") * 1.7f;
        spriteBatch.DrawString(font, "PAUSED", new Vector2(panel.X + (panel.Width - pausedSize.X) * 0.5f, panel.Y + 36), new Color(140, 225, 255), 0f, Vector2.Zero, 1.7f, SpriteEffects.None, 0f);

        DrawMenuItemList(spriteBatch, pixel, font, panel, PauseMenuItems, _pauseSelectedIndex, GetPauseItemRect, new Color(55, 130, 210) * 0.45f, new Color(110, 225, 255) * 0.85f, 1.9f, centerText: true);
    }

    public void DrawResetConfirm(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport)
    {
        spriteBatch.Draw(pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.Black * 0.55f);

        Rectangle panel = GetResetConfirmLayout(viewport);
        spriteBatch.Draw(pixel, panel, new Color(12, 18, 32) * 0.95f);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, panel, new Color(255, 200, 95) * 0.8f, 2f);

        Vector2 titleSize = font.MeasureString("RESET SIMULATION?") * 0.85f;
        spriteBatch.DrawString(font, "RESET SIMULATION?", new Vector2(panel.X + (panel.Width - titleSize.X) * 0.5f, panel.Y + 20), new Color(255, 215, 110), 0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
        Vector2 subSize = font.MeasureString("Return ship to launchpad?") * 0.68f;
        spriteBatch.DrawString(font, "Return ship to launchpad?", new Vector2(panel.X + (panel.Width - subSize.X) * 0.5f, panel.Y + 50), Color.White * 0.78f, 0f, Vector2.Zero, 0.68f, SpriteEffects.None, 0f);

        DrawMenuItemList(spriteBatch, pixel, font, panel, ResetConfirmItems, _resetConfirmSelectedIndex, GetResetConfirmItemRect, new Color(210, 145, 45) * 0.45f, new Color(255, 210, 100) * 0.9f, centerText: true);
    }

    public void DrawGameOver(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Viewport viewport)
    {
        Rectangle panel = GetGameOverLayout(viewport);
        spriteBatch.Draw(pixel, panel, new Color(18, 12, 16) * 0.92f);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, panel, new Color(255, 100, 80) * 0.85f, 2f);

        Vector2 titleSize = font.MeasureString("GAME OVER") * 0.85f;
        spriteBatch.DrawString(font, "GAME OVER", new Vector2(panel.X + (panel.Width - titleSize.X) * 0.5f, panel.Y + 18), new Color(255, 105, 85), 0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
        Vector2 reasonSize = font.MeasureString(GameOverReason) * 0.65f;
        spriteBatch.DrawString(font, GameOverReason, new Vector2(panel.X + (panel.Width - reasonSize.X) * 0.5f, panel.Y + 48), Color.White * 0.85f, 0f, Vector2.Zero, 0.65f, SpriteEffects.None, 0f);

        DrawMenuItemList(spriteBatch, pixel, font, panel, GameOverItems, _gameOverSelectedIndex, GetGameOverItemRect, new Color(200, 70, 55) * 0.45f, new Color(255, 130, 100) * 0.9f, centerText: true);
    }

    private static void DrawMenuItemList(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle panel,
        string[] items,
        int selectedIndex,
        Func<Rectangle, int, Rectangle> getRect,
        Color highlightFill,
        Color highlightBorder,
        float textScale = 0.95f,
        bool centerText = false)
    {
        float padScale = textScale / 0.95f;
        for (int i = 0; i < items.Length; i++)
        {
            Rectangle itemRect = getRect(panel, i);
            bool selected = i == selectedIndex;

            if (selected)
            {
                spriteBatch.Draw(pixel, itemRect, highlightFill);
                DrawPrimitives.DrawRectOutline(spriteBatch, pixel, itemRect, highlightBorder, 1f * padScale);
            }

            Color textColor = selected ? Color.White : Color.White * 0.82f;
            Vector2 textPos;
            if (centerText)
            {
                Vector2 textSize = font.MeasureString(items[i]) * textScale;
                textPos = new Vector2(itemRect.X + (itemRect.Width - textSize.X) * 0.5f, itemRect.Y + (itemRect.Height - textSize.Y) * 0.5f);
            }
            else
            {
                textPos = new Vector2(itemRect.X + 14f * padScale, itemRect.Y + 9f * padScale);
            }
            spriteBatch.DrawString(font, items[i], textPos, textColor, 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }
    }

    private static void UpdateSelectableList(
        int itemCount,
        Func<int, Rectangle> getItemRect,
        ref int selectedIndex,
        KeyboardState keyboard,
        KeyboardState prevKeyboard,
        MouseState mouse,
        MouseState prevMouse,
        Action<int> onActivate)
    {
        if (IsKeyPressed(keyboard, prevKeyboard, Keys.Up) || IsKeyPressed(keyboard, prevKeyboard, Keys.W))
            selectedIndex = (selectedIndex - 1 + itemCount) % itemCount;
        else if (IsKeyPressed(keyboard, prevKeyboard, Keys.Down) || IsKeyPressed(keyboard, prevKeyboard, Keys.S))
            selectedIndex = (selectedIndex + 1) % itemCount;

        bool mouseMoved = mouse.X != prevMouse.X || mouse.Y != prevMouse.Y;
        bool leftClicked = mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released;

        for (int i = 0; i < itemCount; i++)
        {
            Rectangle itemRect = getItemRect(i);
            if (itemRect.Contains(mouse.Position))
            {
                if (mouseMoved || leftClicked)
                    selectedIndex = i;

                if (leftClicked)
                {
                    onActivate(i);
                    return;
                }
            }
        }

        if (IsKeyPressed(keyboard, prevKeyboard, Keys.Enter) || IsKeyPressed(keyboard, prevKeyboard, Keys.Space))
            onActivate(selectedIndex);
    }

    private static bool IsKeyPressed(KeyboardState current, KeyboardState previous, Keys key) =>
        current.IsKeyDown(key) && !previous.IsKeyDown(key);

    private static Rectangle GetStartMenuItemRect(Viewport viewport, SpriteFont titleFont, int index)
    {
        const int width = 720;
        const int height = 96;
        const int buttonGap = 24;
        const int titleY = 48;
        int x = Math.Max(40, viewport.Width - width - 48);
        int titleBottom = titleY + (int)(titleFont.MeasureString("OrbSim").Y * 1.5f);
        int baseY = titleBottom + buttonGap * 3 + 36;
        int y = baseY + index * (height + buttonGap);
        return new Rectangle(x, y, width, height);
    }

    private Rectangle GetPauseLayout(Viewport viewport)
    {
        int width = (IsShowingControls || IsShowingEncyclopedia) ? 1040 : 840;
        int height = IsShowingControls ? 858 : IsShowingEncyclopedia ? 780 : 648;
        return new Rectangle((viewport.Width - width) / 2, (viewport.Height - height) / 2, width, height);
    }

    private static Rectangle GetPauseItemRect(Rectangle panel, int index) =>
        new(panel.X + 48, panel.Y + 152 + index * 116, panel.Width - 96, 96);

    private static Rectangle GetPauseControlsBackRect(Rectangle panel) =>
        new(panel.X + 48, panel.Bottom - 108, panel.Width - 96, 64);

    private static Rectangle GetResetConfirmLayout(Viewport viewport)
    {
        const int width = 400;
        const int height = 220;
        return new Rectangle((viewport.Width - width) / 2, (viewport.Height - height) / 2, width, height);
    }

    private static Rectangle GetResetConfirmItemRect(Rectangle panel, int index) =>
        new(panel.X + 24, panel.Y + 88 + index * 58, panel.Width - 48, 48);

    private static Rectangle GetGameOverLayout(Viewport viewport)
    {
        const int width = 440;
        const int height = 220;
        return new Rectangle((viewport.Width - width) / 2, Math.Max(24, (int)(viewport.Height * 0.14f)), width, height);
    }

    private static Rectangle GetGameOverItemRect(Rectangle panel, int index) =>
        new(panel.X + 24, panel.Y + 88 + index * 58, panel.Width - 48, 48);
}
