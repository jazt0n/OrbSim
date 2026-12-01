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
                "If your ship has fuel, hold [SPACE] to ignite the engine and blast off! Be careful to manage your trajectory, heating, and fuel usage so that you don't experience a Rapid Unscheduled Dissasembly"),
            new Entry(
                "Orbit",
                "Orbiting an object requires you to be simultaneously falling into it while going fast enough sideways to continuously miss it. The art of achieving an orbit has a steep learning curve and is sometimes counter-intuitive. If all else fails or you're feeling particularly lazy, just press [C] for the ship's autopilot to circularize the orbit for you."),
            new Entry(
                "Landing",
                "In essentially every type of vehicle, the start and the end are the most dangerous portions of the journey. Most car accidents happen close to home, most plane crashes happen at take-off or landing, and most spacecraft losses happen during launch or landing. Because of the immense distances, velocities, and reliance on computer control as opposed to human piloting, landing a robitic spacecraft has been a notoriously difficult task. All one needs to do for a landing is to make their velocity 0 m/s precisely when they reach an altitude of 0 m. Mistiming this, either by reaching 0 m/s above the ground or going faster than 0 m/s at 0 altitude, is almost always going to end in a very expensive smoking crater. Thankfully for us OrbSimmers (trademark pending), holding retrograde and firing the engine while in low orbit does 99% of the work in a landing."),
            new Entry(
                "Aerodynamic Heating",
                "When an object is going sufficiently fast enough through an atmosphere, the area in first contact with the atmosphere will begin to rapidly heat up and become covered in very high temperature plasma. Contrary to popular belief, this isn't caused by friction, but by the object compressing the air infront of it. Managing this heating is a problem of utmost importance in spaceflight and hypersonic aircraft. This is usually done with ablative heat-shields, which are powdery substances which are heated up and then ablated (carried away by the air) from the ship, thereby removing much of the heat. The Columbia shuttle disaster in 2003 happened because one of heat shield tiles on the leading edge of the left wing was damaged on launch, and the re-entry plasma bored a hole through the wing and caused the aerodynamic breakup of the entire shuttle during re-entry."),
            new Entry(
                "Aerobraking",
                "In spaceflight, there are many techniques used to reduce the amount of fuel a spacecraft needs to do stuff. Aerobraking is, as one might figure out by the name, using the atmosphere of a planet to slow a ship down (instead of using fuel). Getting the right angle and periapsis height is incredibly tricky to do and has very fine margins, as too low and you destroy your very expensive space ship by overheating, and too high and you might not slow down as much as you need."),
            new Entry(
                "Gravity Assist",
                "Another very useful fuel-saving technique in spaceflight, a gravity assist involves using an object's gravity to change the trajectory of a ship and reduce the amount of fuel needed to reach distant destinations. The Parker Solar Probe, which is currently sundiving, performed 7 gravity assists off of Venus to alter is trajectory closer and closer to the Sun. When a ship performs a gravity assist, it actually steals some of the object's kinetic energy, which may be considered rude to do without asking. The impetus for the Voyager program (Voyager 1 and 2) came about because of a once-in-a-century alignment of 4 outer Solar System gas giants, which allowed the probes to perform multiple successive gravity assists and reach escape velocity from the Solar System itself."),
            new Entry(
                "Crashing",
                "Crashing is the most spectacular way for a mission to end. Since the ship is uncrewed, the only harm is the space program's increasing constricted budget. The best way to violently crash your spacecraft is to misjudge your approach speed and impact the ground at over 80 m/s, either through a bad landing or not fixing your impact trajectory when travelling to another planet. Burning up in the atmosphere, getting too close to the sun, or being ejected from the solar system are other fun and exciting ways to end your mission. If you value having an intact spacecraft, avoiding all of the above is recommended.")
        ]),
        new Section("Terms",
        [
            new Entry(
                "Delta-V",
                "Delta-V, as in the greek symbol '\u0394', is a concept in physics which, for spaceflight, denotes a spacecraft's capability to change its current velocity using propulsion (the big flamey thing on the bottom of the ship). 1000 m/s of Delta-V means that the ship can change its current velocity by 1000 m/s, additively or subtractively. Going anywhere in space, at least with current technology, requires some type of fuel which can be thrown out the back of a spaceship very fast, and through Newton's 3rd law of motion, that fuel exerts a force back onto the ship, propelling it forward. If we ever create warp drives or engines that don't require reaction mass, this will change, but as of now we are shackled by physics."),
            new Entry(
                "Apoapsis / Periapsis",
                "The apoapsis is the highest point of an orbit and thereby the periapsis is the lowest point of an orbit. When orbiting Earth, your ship's velocity is at its lowest when it reaches the apoasis, and is going the fastest at the periapsis. To raise or lower your apoapsis, you must fire your engines from the periapsis, and to raise or lower your periapsis you must fire your engines at apoapsis. Depending on which object you are orbiting they can be called different names such as Apolune/Perilune around the Moon, Apogee/Perigee around the Earth, and Aphelion/Perihelion for the Sun among many others. You can see the positions of both on your orbit by the \"Ap\" and \"Pe\" marks, and can see their altitudes in the telemetry hud readout at the top-center of the screen."),
            new Entry(
                "Prograde / Retrograde",
                "In orbital mechanics, prograde is the direction that an object's velocity will take it in the future, and retrograde is in the opposite direction of prograde. A spacecraft in orbit, when pointing prograde and firing its engine, will raise the height of its orbit on the opposite side. Firing while pointing retrograde will lower its orbit on the opposite side. A ship in Low Earth Orbit (LEO), firing pointing retrograde long enough, will lower its orbit sufficient to intercept the atmosphere and re-enter. This is why throwing a baseball from the ISS directly at Earth, even with considerable force, will not cause it to return, because it is not being sufficiently decelerated in the right direction."),
            new Entry(
                "Sphere of Influence (SOI)",
                "The Sphere of Influence of an astronomical body is the radius in which another object's trajectory is noticably altered by its gravity. When a ship enters another SOI, timewarp is automatically switched off so that it doesn't immediately fly past its destination. As the ship gets closer to the gravity well of an object, the affect of its gravity on its trajectory is inversely proportional to its distance from the object. However, the higher a ship's velocity is, the less the gravity well affects it."),
            new Entry(
                "Timewarp",
                "Timewarp is an absolute necessary quality of life feature which lets you accelerate the passage of time so that you don't have to wait literal hours in interplanetary space. Since current methods of space travel are more of the 'fire your engine for 7 minutes and coast for 7 years' type, being able to conveniently speed up time makes spaceflight simulations actually fun. Pressing numbers 1 - 5 activates increasingly faster timewarp options, with the highest being 512x.")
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
                "The closest planet in similarity to Earth in the Solar system. Despite being named after the Roman Goddess of Love, this planet hates you, personally. A thick atmosphere, close proximity to the Sun, and off-putting appearance veils a world of crushing pressure, acid rain, and complete incompatibility with life (at least on the surface). Though it is believed to have once been extremely alike to Earth in atmospheric pressure and composition, a runway greenhouse effect has left it is a monsterous shadow of its former self."),
            new Entry(
                "Mars",
                "The shoe-in destination for interplanetary scientific curiosity, Mars is a wonderful destination for an interplanetary mission. A thin atmosphere hovers above its small stature, being nearly equivalent in size to the Moon. The largest canyon in the solar system, Valles Marineris, and the largest mountain, Olympus Mons, are both found here. It is orbited by two asteroidal moons named Phobos and Deimos (the former of which is not included in OrbSim)."),
            new Entry(
                "Deimos",
                "One of the two moons of Mars, Deimos (meaning Death in Latin, spooky) is a likely captured asteroid. Unfortunately for Mars, Solar eclipses with Deimos from Mars are not nearly as spectacular as they are with Earth's Moon."),
            new Entry(
                "Jupiter",
                "A gigantic gaseous planet devoid of solid ground, Jupiter is immensely opposing, but vital to life on Earth. Incoming asteroids and long-period comets either crash into or are redirected away from the inner solar system thanks to Jupiter's immense mass. Its Great Red Spot is the largest storm in the solar system. Orbiting Jupiter (among others) are the 4 Gallilean moons Io, Europa, Ganymede, and Callisto. The first three of these exhibit a trait known as Orbital Resonance, whereby the ratio between each moon's orbital period is almost exact 4:2:1, meaning for every orbit Ganymede makes around Jupiter, Europa orbits twice, and Io orbits four times. The latter 3 moons are the target of the European Space Agency (ESA)'s Jupiter Icey Moons Explorer (JUICE) spacecraft."),
            new Entry(
                "Io",
                "The innermost moon of Jupiter, Io is a world of extremes. It has the highest gravity of any moon in the Solar system, the most geological activity of any object in the Solar System (with over 400 volcanoes), and the easiest name to type. Io's volcanism is caused by the stretch-and-squeeze exerted on it by Jupiter's gravity, sort of like how repeatedly squeezing a stress ball warms it up."),
            new Entry(
                "Europa",
                "The smallest Galilean moon, Europa is still interesting despite being the runt of the litter. Below its rocky surface lies a subsurface ocean, one of many believed to exist in some moons of gas giants in the Solar System. Europa Clipper a NASA mission launched in 2024 and expected to arrive at Jupiter by 2030, aims to study Europa's subsurface ocean for signs of extraterrestial life through upwards of 49 fly-bys."),
            new Entry(
                "Ganymede",
                "The largest moon in the entire Solar System. Ganymede is larger than the planet Mercury, which was so embarrased by this fact it neglected to include itself in OrbSim. Despite being larger, though, it is considerably less dense, resulting in Mercury being more massive. So it's more massive than Mercury but less massive than Mercury... this is confusing."),
            new Entry(
                "Callisto",
                "The outermost Galilean moon of Jupiter, Callisto is an absolute trooper. Pockmarked by the most amount of craterage in the entire Solar System, its appearance somewhat resembles a pancake covered in sugary sprinkes, at least to someone with severely degraded eyesight. Because of its incredibly rude exclusion from the Jupiter Moon Orbital Resonance Club (JMORC), it does not experience any tidal heating and as such is very icey."),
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
                if (!section.IsExpanded)
                {
                    for (int j = 0; j < section.Entries.Count; j++)
                        section.Entries[j].IsExpanded = false;
                }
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
