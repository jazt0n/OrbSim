using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace OrbSim;

internal sealed class EncyclopediaMenu
{
    private sealed class Entry(string title, string body)
    {
        public string Title { get; } = title;
        public string Body { get; } = body;
        public bool IsExpanded { get; set; }
    }

    private sealed class Section(string title, List<Entry> entries)
    {
        public string Title { get; } = title;
        public List<Entry> Entries { get; } = entries;
        public bool IsExpanded { get; set; }
    }

    private readonly List<Section> _sections =
    [
        new Section("How-To",
        [
            new Entry(
                "Take-Off",
                "If your ship has fuel, hold [SPACE] to ignite the engine and blast off! Be careful to manage your trajectory, heating, and fuel usage so that experience a Rapid Unscheduled Dissasembly"),
            new Entry(
                "Orbit",
                "Orbiting an object requires you to be simultaneously falling into while going fast enough sideways to continually miss it. The art of achieving an orbit has a steep learning curve and is sometimes counter-intuitive. If all else fails or you're feeling particularly lazy, just press [C] for the ship's autopilot to circularize the orbit for you."),
            new Entry(
                "Crash",
                "Crashing is the most spectacular way for a mission to end. Since the ship is uncrewed, the only harm is the space program's increasing constricted budget. The best way to violently crash your spacecraft is to misjudge your approach speed and impact the ground at over 80 m/s, either through a bad landing or not fixing your impact trajectory when travelling to another planet. Burning up in the atmosphere, getting to close to the sun, or being ejected from the solar system are other fun and exciting ways to end your mission. If you value having an intact spacecraft, avoiding all of the above is recommended.")
        ]),
        new Section("Terms",
        [
            new Entry(
                "Delta-V",
                "Delta-V, as in the greek symbol \u0394, is a concept in physics which, for spaceflight, denotes a spacecraft's capability to change its current velocity using propulsion (the big flamey thing on the bottom of the ship). 1000 m/s of Delta-V means that the ship can change its current velocity by 1000 m/s, additively or subtractively. Going anywhere in space, at least with current technology, requires some type of fuel which can be thrown out the back of a spaceship very fast, and through Newton's 3rd law of motion, that fuel exerts a force back onto the ship, propelling it forward. If we ever create warp drives or engines that don't require reaction mass, this will change, but as of now we are shackled by physics."),
            new Entry(
                "Apoapsis / Periapsis",
                "The apoapsis is the highest point of an orbit and thereby the periapsis is the lowest point of an orbit. When orbiting Earth, your ship's velocity is at its lowest when it reaches the apoasis, and is going the fastest as the periapsis. To raise or lower your apoapsis, you must fire your engines from the periapsis, and to raise or lower your periapsis you must fire your engines at apoapsis. Depending on which object you are orbiting they can be called different names such as Apolune/Perilune around the Moon, Apogee/Perigee around the Earth, and Aphelion/Perihelion for the Sun among many others. You can see the positions of both on your orbit by the \"Ap\" and \"Pe\" marks, and can see their altitudes in the telemetry hud readout at the top-center of the screen."),
            new Entry(
                "Timewarp",
                "Timewarp is a an absolute necessary quality of life feature which lets you accelerate the passage of time so that you don't have to wait literal hours in interplanetary space. Since current methods of space travel are more of the 'fire your engine for a 7 minutes and coast for 7 years'  type, being able to conveniently speed up time makes spaceflight simulations actually fun. Pressing numbers 1 - 5 activates increasingly faster timewarp options, with the highest being 512x.")
        ]),
        new Section("Astronomical Objects",
        [
            new Entry(
                "Sun",
                "A great big ball of fire at the center of the universe. Actually, its not made of fire. Or at the center of the universe. Consider keeping your distance; getting rid of heat is very difficult in space and the sun is very good at giving it off."),
            new Entry(
                "Earth",
                "Home sweet home, and definitely the greatest planet in the universe (no bias)."),
            new Entry(
                "Moon",
                "Earth's only natural satellite (usually), the moon is very shiny, dusty, and loves water. A mission to land on the moon should be the first objective of any properly ambitious space program."),
            new Entry(
                "Venus",
                "The closest planet in similarity to Earth in the Solar system. Despite being named after the Roman Goddess of Love, this planet hates you, personally. A thick atmosphere, close proximity to the Sun, and off-putting appearance veils a world of crushing pressure, acid rain, and complete incompatibility with life (at least on the surface). Though it is believed to have been once very similar to Earth, it is a monsterous shadow of its former self."),
            new Entry(
                "Mars",
                "The shoe-in destination for interplanetary scientific curiosity, Mars is a wonderful destination for an interplanetary mission. A thin atmosphere hovers above its small stature, being nearly equivalent in size to the Moon. The largest canyon in the solar system, Valis Marinaris, and the largest mountain, Olympus Mons, are both found here. It is orbited by two asteroidal moons named Phobos and Deimos (the former of which is not included in OrbSim)."),
            new Entry(
                "Deimos",
                "One of the two moons of Mars, Deimos (meaning Death in Latin, spooky) is a likely captured asteroid. Unfortunately for Mars, Solar eclipses with Deimos are not nearly as spectacular as they are with Earth's Moon."),
            new Entry(
                "Jupiter",
                "A gigantic gaseous planet devoid of solid ground, Jupiter is immensely opposing, but vital to Earth. Incoming asteroids and long-period comets either crash into or are redirected from the inner solar system thanks to Jupiter's immense mass. Its Great Red Spot is the largest storm in the solar system. Orbiting Jupiter (among others) are the 4 Gallilean moons Io, Europa, Ganymede, and Callisto."),
            new Entry(
                "Pluto",
                "Because of the tyranny of the International Astronomical Union, referring to Pluto as a planet is technically incorrect, but in all of our hearts it will forever remain true. Well, since it's classed a 'Minor Planet' it still kind of is one, but it really just isn't the same. After its incredible distance, lack of sunlight, and miniscule number of visitors (just New Horizons in 2015), that was sort of all it had left. Due to the aforementioned distance, making it all the way to Pluto is an unenviable task.")
        ])
    ];

    private float _scrollOffset;
    private float _maxScroll;

    public void Reset()
    {
        _scrollOffset = 0f;
        _maxScroll = 0f;
        for (int i = 0; i < _sections.Count; i++)
        {
            _sections[i].IsExpanded = false;
            for (int j = 0; j < _sections[i].Entries.Count; j++)
                _sections[i].Entries[j].IsExpanded = false;
        }
    }

    public bool Update(
        Rectangle panel,
        Rectangle backRect,
        SpriteFont font,
        KeyboardState keyboard,
        KeyboardState prevKeyboard,
        MouseState mouse,
        MouseState prevMouse)
    {
        bool clickedBack = mouse.LeftButton == ButtonState.Pressed &&
                           prevMouse.LeftButton == ButtonState.Released &&
                           backRect.Contains(mouse.Position);
        if (clickedBack || IsKeyPressed(keyboard, prevKeyboard, Keys.Enter) || IsKeyPressed(keyboard, prevKeyboard, Keys.Space))
            return true;

        Rectangle contentRect = GetContentRect(panel);
        float totalHeight = MeasureTotalHeight(contentRect.Width - 20, font);
        _maxScroll = MathF.Max(0f, totalHeight - contentRect.Height);

        int wheelDelta = mouse.ScrollWheelValue - prevMouse.ScrollWheelValue;
        if (wheelDelta != 0)
            _scrollOffset -= (wheelDelta / 120f) * 48f;

        if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S))
            _scrollOffset += 6f;
        if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W))
            _scrollOffset -= 6f;

        _scrollOffset = Math.Clamp(_scrollOffset, 0f, _maxScroll);

        if (mouse.LeftButton == ButtonState.Pressed &&
            prevMouse.LeftButton == ButtonState.Released &&
            contentRect.Contains(mouse.Position))
        {
            HandleClick(contentRect, font, mouse.Position);
        }

        return false;
    }

    private void HandleClick(Rectangle contentRect, SpriteFont font, Point mousePos)
    {
        int itemWidth = contentRect.Width - 20;
        float y = contentRect.Y - _scrollOffset;

        for (int s = 0; s < _sections.Count; s++)
        {
            var section = _sections[s];
            Rectangle secRect = new(contentRect.X, (int)y, itemWidth, 54);
            if (secRect.Contains(mousePos))
            {
                section.IsExpanded = !section.IsExpanded;
                return;
            }
            y += 62f;

            if (!section.IsExpanded)
                continue;

            for (int e = 0; e < section.Entries.Count; e++)
            {
                var entry = section.Entries[e];
                Rectangle entryRect = new(contentRect.X + 24, (int)y, itemWidth - 24, 46);
                if (entryRect.Contains(mousePos))
                {
                    entry.IsExpanded = !entry.IsExpanded;
                    return;
                }
                y += 52f;

                if (entry.IsExpanded)
                {
                    List<string> lines = WrapText(font, entry.Body, itemWidth - 72, 0.95f);
                    float bodyHeight = lines.Count * 26f + 22f;
                    y += bodyHeight + 8f;
                }
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Rectangle panel, Rectangle backRect)
    {
        const float titleScale = 1.6f;
        Vector2 titleSize = font.MeasureString("ENCYCLOPEDIA") * titleScale;
        spriteBatch.DrawString(
            font,
            "ENCYCLOPEDIA",
            new Vector2(panel.X + (panel.Width - titleSize.X) * 0.5f, panel.Y + 32),
            new Color(140, 225, 255),
            0f,
            Vector2.Zero,
            titleScale,
            SpriteEffects.None,
            0f);

        Rectangle contentRect = GetContentRect(panel);
        int itemWidth = contentRect.Width - 20;
        float totalHeight = MeasureTotalHeight(itemWidth, font);
        _maxScroll = MathF.Max(0f, totalHeight - contentRect.Height);
        _scrollOffset = Math.Clamp(_scrollOffset, 0f, _maxScroll);

        spriteBatch.End();
        var gd = spriteBatch.GraphicsDevice;
        Rectangle prevScissor = gd.ScissorRectangle;
        gd.ScissorRectangle = Rectangle.Intersect(contentRect, gd.Viewport.Bounds);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, new RasterizerState { ScissorTestEnable = true });

        float y = contentRect.Y - _scrollOffset;
        for (int s = 0; s < _sections.Count; s++)
        {
            var section = _sections[s];
            Rectangle secRect = new(contentRect.X, (int)y, itemWidth, 54);
            spriteBatch.Draw(pixel, secRect, new Color(24, 44, 76) * 0.92f);
            DrawPrimitives.DrawRectOutline(spriteBatch, pixel, secRect, new Color(110, 215, 255) * 0.75f, 1.5f);
            string secPrefix = section.IsExpanded ? "[-] " : "[+] ";
            spriteBatch.DrawString(font, secPrefix + section.Title, new Vector2(secRect.X + 16, secRect.Y + 12), new Color(165, 235, 255), 0f, Vector2.Zero, 1.22f, SpriteEffects.None, 0f);
            y += 62f;

            if (!section.IsExpanded)
                continue;

            for (int e = 0; e < section.Entries.Count; e++)
            {
                var entry = section.Entries[e];
                Rectangle entryRect = new(contentRect.X + 24, (int)y, itemWidth - 24, 46);
                spriteBatch.Draw(pixel, entryRect, (entry.IsExpanded ? new Color(34, 62, 98) : new Color(18, 30, 52)) * 0.92f);
                DrawPrimitives.DrawRectOutline(spriteBatch, pixel, entryRect, new Color(110, 200, 255) * 0.55f, 1.2f);
                string entryPrefix = entry.IsExpanded ? "[-] " : "[+] ";
                spriteBatch.DrawString(font, entryPrefix + entry.Title, new Vector2(entryRect.X + 14, entryRect.Y + 10), Color.White * 0.94f, 0f, Vector2.Zero, 1.08f, SpriteEffects.None, 0f);
                y += 52f;

                if (entry.IsExpanded)
                {
                    List<string> lines = WrapText(font, entry.Body, itemWidth - 72, 0.95f);
                    int bodyHeight = (int)(lines.Count * 26f + 22f);
                    Rectangle bodyRect = new(contentRect.X + 36, (int)y, itemWidth - 36, bodyHeight);
                    spriteBatch.Draw(pixel, bodyRect, new Color(10, 16, 28) * 0.92f);
                    DrawPrimitives.DrawRectOutline(spriteBatch, pixel, bodyRect, new Color(110, 200, 255) * 0.35f, 1f);

                    for (int l = 0; l < lines.Count; l++)
                    {
                        spriteBatch.DrawString(
                            font,
                            lines[l],
                            new Vector2(bodyRect.X + 16, bodyRect.Y + 10 + l * 26f),
                            Color.White * 0.86f,
                            0f,
                            Vector2.Zero,
                            0.95f,
                            SpriteEffects.None,
                            0f);
                    }
                    y += bodyHeight + 8f;
                }
            }
        }

        spriteBatch.End();
        gd.ScissorRectangle = prevScissor;
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

        if (_maxScroll > 0f)
        {
            Rectangle track = new(contentRect.Right - 10, contentRect.Y, 8, contentRect.Height);
            spriteBatch.Draw(pixel, track, new Color(20, 32, 54) * 0.8f);
            float thumbRatio = Math.Clamp(contentRect.Height / totalHeight, 0.12f, 1f);
            int thumbH = Math.Max(28, (int)(track.Height * thumbRatio));
            int thumbY = track.Y + (int)((track.Height - thumbH) * (_scrollOffset / _maxScroll));
            spriteBatch.Draw(pixel, new Rectangle(track.X, thumbY, track.Width, thumbH), new Color(120, 220, 255) * 0.8f);
        }

        spriteBatch.Draw(pixel, backRect, new Color(55, 130, 210) * 0.45f);
        DrawPrimitives.DrawRectOutline(spriteBatch, pixel, backRect, new Color(110, 225, 255) * 0.85f, 2f);
        const float backScale = 1.36f;
        Vector2 backSize = font.MeasureString("BACK") * backScale;
        Vector2 backPos = new(backRect.X + (backRect.Width - backSize.X) * 0.5f, backRect.Y + (backRect.Height - backSize.Y) * 0.5f);
        spriteBatch.DrawString(font, "BACK", backPos, Color.White, 0f, Vector2.Zero, backScale, SpriteEffects.None, 0f);
    }

    private float MeasureTotalHeight(int itemWidth, SpriteFont font)
    {
        float total = 0f;
        for (int s = 0; s < _sections.Count; s++)
        {
            var section = _sections[s];
            total += 62f;
            if (!section.IsExpanded)
                continue;

            for (int e = 0; e < section.Entries.Count; e++)
            {
                var entry = section.Entries[e];
                total += 52f;
                if (entry.IsExpanded)
                {
                    List<string> lines = WrapText(font, entry.Body, itemWidth - 72, 0.95f);
                    total += lines.Count * 26f + 22f + 8f;
                }
            }
        }
        return total;
    }

    private static Rectangle GetContentRect(Rectangle panel) =>
        new(panel.X + 44, panel.Y + 104, panel.Width - 88, panel.Height - 232);

    private static List<string> WrapText(SpriteFont font, string text, float maxWidth, float scale)
    {
        var lines = new List<string>();
        string[] words = text.Split(' ');
        string current = string.Empty;

        for (int i = 0; i < words.Length; i++)
        {
            string candidate = string.IsNullOrEmpty(current) ? words[i] : $"{current} {words[i]}";
            if (font.MeasureString(candidate).X * scale <= maxWidth)
            {
                current = candidate;
            }
            else
            {
                if (!string.IsNullOrEmpty(current))
                    lines.Add(current);
                current = words[i];
            }
        }

        if (!string.IsNullOrEmpty(current))
            lines.Add(current);

        return lines;
    }

    private static bool IsKeyPressed(KeyboardState current, KeyboardState previous, Keys key) =>
        current.IsKeyDown(key) && !previous.IsKeyDown(key);
}
