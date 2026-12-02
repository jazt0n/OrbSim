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
        new Section("How do I...",
        [
            new Entry(
                "Play OrbSim",
                "First off, you don't 'play' OrbSim. You experience and behold OrbSim, in all of its MS Paint glory. Also, OrbSim is not a game; it's a deep and thoughtful simulator. If you'd like a non-narcissistic answer, OrbSim is a somewhat difficult game to play if you haven't played other spaceflight simulators like Kerbal Space Program or Spaceflight Simulator. Orbital mechanics, especially to someone who's never interacted with it like this before, is extremely counterintuitive and confusing. The best advice for you is to simply continue messing around, blowing up, and understanding the pattern. The circularize orbit button [C] is your best friend, so use it!"),
            new Entry(
                "Take-Off",
                "If your ship has fuel, hold [SPACE] to ignite the engine and blast off! Be careful to manage your trajectory, heating, and fuel usage so that you don't experience a Rapid Unscheduled Disassembly."),
            new Entry(
                "Orbit",
                "Orbiting an object requires you to be simultaneously falling into it while going fast enough sideways to continuously miss it. The art of achieving an orbit has a steep learning curve and is sometimes counter-intuitive. If your orbit line rises above the atmosphere but does not fully circle the Earth, you are suborbital. If all else fails or you're feeling particularly lazy, just press [C] for the ship's autopilot to circularize the orbit for you."),
            new Entry(
                "Rendezvous",
                "One of the most difficult concepts in spaceflight is orbital rendezvousing, to which I'll give a watered down explanation and thereafter ask you to just Google it or watch a Scott Manley tutorial. When two ships are in orbit of Earth and one wants to meet up with the other, their orbital heights are incredibly important. Since a lower orbit means a faster speed along a smaller distance, a spacecraft in a lower orbit than another will travel faster. If a spacecraft wants to meet up with another spacecraft in the same orbit but slightly ahead, it can temporarily lower its orbit to increase its velocity, and then raise its orbit back up to intersect its buddy. Likewise, a ship trying to rendezvous with another ship in the same orbit but behind it can raise its orbit temporarily to slow down and allow the other ship to catch up, and then lower its orbit back to its original height to intersect the other ship. This is considerably easier to do in OrbSim, a 2D simulation, than in something like Kerbal Space Program which is 3D and therefore has a whole other axis which needs to be meticulously aligned. This rendezvous concept is a perfect analogy for an interplanetary transfer from Earth to another planet in the Solar System. Explaining Hohmann transfers is above my pay grade ($0), so I'll leave that as an exercise for the reader (just Google it, pleaseee)."),
            new Entry(
                "Land",
                "In essentially every type of vehicle, the start and the end are the most dangerous portions of the journey. Most car accidents happen close to home, most plane crashes happen at take-off or landing, and most spacecraft losses happen during launch or landing. Because of the immense distances, velocities, and reliance on computer control as opposed to human piloting, landing a robotic spacecraft has been a notoriously difficult task. All one needs to do for a landing is to make their velocity 0 m/s precisely when they reach an altitude of 0 m. Mistiming this, either by reaching 0 m/s above the ground or going faster than 0 m/s at 0 altitude, is almost always going to end in a very expensive smoking crater. Thankfully for us OrbSimmers (trademark pending), holding retrograde and firing the engine while in low orbit does 99% of the work in a landing."),
            new Entry(
                "Aerobrake",
                "In spaceflight, there are many techniques used to reduce the amount of fuel a spacecraft needs to do stuff. Aerobraking is, as one might figure out by the name, using the atmosphere of a planet to slow a ship down (instead of using fuel). Getting the right angle and periapsis height is incredibly tricky to do and has very fine margins, as too low and you destroy your very expensive spaceship through overheating, and too high and you might not slow down as much as you need. Spaceflight is completely stuffed with risk, so take one and aerobrake to your heart's content! You like the part where I didn't actually tell you how to actually aerobrake? Yeah, I bet you did..."),
            new Entry(
                "Gravity Assist",
                "Another very useful fuel-saving technique in spaceflight, a gravity assist involves using an object's gravity to change the trajectory of a ship and reduce the amount of fuel needed to reach distant destinations. The Parker Solar Probe, which is currently sundiving, performed 7 gravity assists off of Venus to alter its trajectory closer and closer to the Sun. When a ship performs a gravity assist, it actually steals some of the object's kinetic energy, which may be considered rude to do without asking. The impetus for the Voyager program (Voyager 1 and 2) came about because of a once-in-two-centuries alignment of 4 outer Solar System gas giants, which allowed the probes to perform multiple successive gravity assists and reach escape velocity from the Solar System itself. Recommendation: just wing it!"),
            new Entry(
                "Crash",
                "Crashing is the most spectacular way for a mission to end. Since the ship is uncrewed, the only harm is the space program's increasingly constricted budget (or whoever you crash it into). The best way to violently crash your spacecraft is to misjudge your approach speed and impact the ground at over 80 m/s, either through a bad landing or not fixing your impact trajectory when traveling to another planet. Burning up in the atmosphere, getting too close to the sun, trying to land on Jupiter, or being ejected from the solar system are other fun and exciting ways to end your mission. If you value having an intact spacecraft, avoiding all of the above is recommended.")
        ]),
        new Section("What is...",
        [
            new Entry(
                "Space",
                "Between the warm glow of galaxies, extreme conditions of planets, and everything else observable, exists an interstitial medium of nothing. Space, which comprises the vast, vast, vast, vast, vast majority of the universe, is a near-complete vacuum which is harshly antithetical to life. Due to the very small number of particles (compared to an atmosphere), there is no sound in space. To get anywhere in the universe, space must be traversed and conquered. Technically, everyone has been to space, since Earth is in space. So we can conclude that every single human ever born is already an astronaut."),
            new Entry(
                "the Ship",
                "Differentiated from the verb (meaning to send something through the mail or wanting two fictional characters to be in a relationship), your Ship is your lifeboat in the dark abyss of space. The off-the-shelf ship you're flying has just shy of 7,500 m/s of Delta-V, and is capable of going everywhere in the solar system and back on a single tank of gas. It has a crash tolerance of 80 m/s, meaning any collision above 80 m/s will result in an unnecessarily violent explosion. Take good care of it; it's quite expensive and the cost of any dents is coming out of your salary."),
            new Entry(
                "Delta-V",
                "Delta-V, as in the Greek symbol '\u0394', is a concept in physics which, for spaceflight, denotes a spacecraft's capability to change its current velocity using propulsion (the big flamey thing on the bottom of the ship). 1000 m/s of Delta-V means that the ship can change its current velocity by 1000 m/s, additively or subtractively. Going anywhere in space, at least with current technology, requires some type of fuel which can be thrown out the back of a spaceship very fast, and through Newton's 3rd law of motion, that fuel exerts a force back onto the ship, propelling it forward. If we ever create warp drives or engines that don't require reaction mass, this will change, but as of now we are shackled by physics."),
            new Entry(
                "the Atmosphere",
                "Some planets, usually due to their strong magnetic fields deflecting apocalyptic solar flares, have a layer of gases of differing composition and differing density buffering the planetary surface and the vacuum of space. Gas giants like Jupiter are entirely composed of their atmosphere, with a center consisting of gas compressed so tightly to become a pseudo-surface. Titan, a moon of Saturn, is the only moon in the Solar System which has a more-than-tenuous atmosphere, which was explored by the Huygens lander in 2005. The atmosphere of Mars is significantly thinner than Earth, having been slowly chipped away by the stellar wind due to the decline of its planetary magnetic field. For OrbSim, the atmosphere is a double-edged sword. It can be harnessed by a landing capsule to slow itself down and land using aerobraking (and parachutes in real life). However, atmospheric heating can very easily be mission-ending if not adequately prepared for or expected."),
            new Entry(
                "Aerodynamic Heating",
                "When an object is going sufficiently fast through an atmosphere, the area in first contact with the atmosphere will begin to rapidly heat up and become covered in very high temperature plasma. Contrary to popular belief, this isn't caused by friction, but by the object compressing the air in front of it. Managing this heating is a problem of utmost importance in spaceflight and hypersonic aircraft. This is usually done with ablative heat-shields, which are powdery substances which are heated up and then ablated (carried away by the air) from the ship, thereby removing much of the heat. The Columbia shuttle disaster in 2003 happened because the heat shield on the leading edge of the left wing was damaged on launch, and the re-entry plasma bored a hole through the wing and caused the aerodynamic breakup of the entire shuttle during re-entry."),
            new Entry(
                "Apoapsis / Periapsis",
                "The apoapsis is the highest point of an orbit and thereby the periapsis is the lowest point of an orbit. When orbiting Earth, your ship's velocity is at its lowest when it reaches the apoapsis, and is going the fastest at the periapsis. To raise or lower your apoapsis, you must fire your engines from the periapsis, and to raise or lower your periapsis you must fire your engines at apoapsis. Depending on which object you are orbiting, they can be called different names such as Apolune/Perilune around the Moon, Apogee/Perigee around the Earth, and Aphelion/Perihelion for the Sun among many others. You can see the positions of both on your orbit by the \"Ap\" and \"Pe\" marks, and can see their altitudes in the telemetry HUD readout at the top-center of the screen."),
            new Entry(
                "Prograde / Retrograde",
                "In orbital mechanics, prograde is the direction that an object's velocity will take it in the future, and retrograde is in the opposite direction of prograde. A spacecraft in orbit, when pointing prograde and firing its engine, will raise the height of its orbit on the opposite side. Firing while pointing retrograde will lower its orbit on the opposite side. A ship in Low Earth Orbit (LEO), firing pointing retrograde long enough, will lower its orbit sufficiently to intercept the atmosphere and re-enter. This is why throwing a baseball from the ISS directly at Earth, even with considerable force, will not cause it to return, because it is not being sufficiently decelerated in the right direction. Thanks to incredible advances in technology, you, yes YOU, can use your ship's autopilot to constantly point towards Prograde [Z] or Retrograde [X]. Isn't the future splendid?"),
            new Entry(
                "the Sphere of Influence (SOI)",
                "The Sphere of Influence of an astronomical body is the radius in which another object's trajectory is noticeably altered by its gravity. As the ship gets closer to the gravity well of an object, the effect of its gravity on its trajectory is inversely proportional to the square of its distance from the object. However, the higher a ship's velocity is, the less the gravity well affects it. When a ship enters another SOI in OrbSim, timewarp is automatically switched off so that it doesn't immediately fly past its destination."),
            new Entry(
                "Escape Velocity",
                "To enter interplanetary (or interstellar) space, a spacecraft has to achieve escape velocity, which is the speed required to raise the apoapsis outside of the sphere of influence of the currently orbited object. To return from Low Lunar Orbit, a spacecraft has to achieve Lunar escape velocity (~190 m/s in OrbSim, ~2,300 m/s in real life). To go interplanetary, a spacecraft has to reach Earth escape velocity (~750 m/s in OrbSim, ~11,200 m/s in real life). To enter interstellar space, a spacecraft has to reach Solar escape velocity (~1,100 m/s in OrbSim, ~42,000 m/s in real life). These values are based on a ship being in the lowest orbit possible, so the higher up your orbit is to start with, the more kinetic energy you can cash in to reduce that fuel cost. Or something like that."),
            new Entry(
                "Timewarp",
                "Timewarp is an absolutely necessary quality-of-life feature which lets you accelerate the passage of time so that you don't have to wait literal hours in interplanetary space. Since current methods of space travel are more of the 'fire your engine for 7 minutes and coast for 7 years' type, being able to conveniently speed up time makes spaceflight simulations actually fun. Pressing numbers 1 - 5 activates increasingly faster timewarp options, with the highest being 512x.")
        ]),
        new Section("Astronomical Objects Catalog",
        [
            new Entry(
                "Solar System",
                "Eight planets, thousands of comets, and millions of asteroids all spin around a multi-billion-year-old star. Located in the Orion Arm, 27,000 light years from the center of the Milky Way Galaxy, it's the only known star system to support life (that we know of) and the only known star system to have taxation (that we know of). The Solar System is our neck of the woods. One may note that the Solar System featured in OrbSim is missing one rocky inner planet (Mercury), and three gassy outer planets (Saturn, Uranus, Neptune). Each planet included in OrbSim poses a different challenge for the player, such as the thick atmosphere of Venus, the distance and small size of Pluto, and the lunar minefield of Jupiter. The inclusion of any other planet would not add any unique challenge to justify its own existence, and so for the sake of preventing scope creep, they have been excluded."),
            new Entry(
                "Sun",
                "A great big ball of fire at the center of the universe. Actually, it's not made of fire, or at the center of the universe. Consider keeping your distance; getting rid of heat is very difficult in space and the sun is very good at giving it off."),
            new Entry(
                "Venus",
                "The closest planet in similarity to Earth in the Solar System. Despite being named after the Roman Goddess of Love, Venus hates you, personally. A thick atmosphere, close proximity to the Sun, and off-putting appearance veils a world of crushing pressure, acid rain, and complete incompatibility with life (at least on the surface). Though it is believed to have once been extremely similar to Earth in atmospheric pressure and composition, a runaway greenhouse effect has left it as a monstrous shadow of its former self. In the 1800s, it was scientific consensus that hidden beneath Venus's opaque cloud layer was a world nearly identical to Earth, with oceans, forests, and potentially advanced civilization. Similar beliefs were held about Mars, especially in regards to Martian canals, which were believed to snake across the surface and have been built by another advanced species. Unfortunately for our dreams of an interplanetary vacation, these theories were totally and completely shattered by the Soviet Venera program's observations of Venus and NASA's Mariner program's observations of Mars. We were so full of hope."),
            new Entry(
                "Earth",
                "Home sweet home, and definitely the greatest planet in the universe (no bias)."),
            new Entry(
                "Moon",
                "Earth's only natural satellite (usually); the Moon is very shiny (kind of), dusty, and loves water. A mission to land on the moon should be the first objective of any properly ambitious space program. The moon is around 400x closer to the Earth than the sun; however the sun is around 400x larger than the moon. From the surface of the Earth, both objects take up identical space in one's field of view. This genuinely suspicious cosmic coincidence is why solar eclipses on Earth are so incredible. What's even more incredible is your optometrist bill if you stare directly at a solar eclipse without protective glasses. In around 620 million years, the Moon will drift far enough away from Earth that solar eclipses will stop completely covering the sun, so enjoy them while they last!"),
            new Entry(
                "Mars",
                "The shoo-in destination for interplanetary scientific curiosity, Mars is a wonderful destination for an interplanetary mission. A thin atmosphere hovers above its small stature, being only half the size of Earth. The largest canyon in the solar system, Valles Marineris, and the largest mountain, Olympus Mons, are both found here. It is orbited by two asteroidal moons named Phobos and Deimos (the former of which is not included in OrbSim). Meteor impacts on the surface of Mars over the last millions of years have repeatedly ejected surface rocks and other debris into interplanetary space, some of which have traveled to Earth, entered the atmosphere, landed, and been recovered and identified by scientists. Over 400 of these meteorites have been found. One sample, known as Allan Hills 84001 (ALH84001), was strongly believed to contain evidence of fossilized Martian microbial organisms, to such an extent that President Bill Clinton made a speech about it in 1996. These theories were later rejected by the consensus scientific community and explained by other abiotic geological phenomena."),
            new Entry(
                "Deimos",
                "One of the two moons of Mars, Deimos (meaning Terror in Greek, spooky) is a likely captured asteroid. Unfortunately for Mars, solar eclipses with Deimos from Mars are not nearly as spectacular as they are with Earth's Moon."),
            new Entry(
                "Jupiter",
                "A gigantic gaseous planet devoid of solid ground, Jupiter is immensely imposing, but vital to life on Earth. Incoming asteroids and long-period comets either crash into or are redirected away from the inner solar system thanks to Jupiter's immense mass. Its Great Red Spot is the largest storm in the solar system. Orbiting Jupiter (among others) are the 4 Galilean moons: Io, Europa, Ganymede, and Callisto. The first three of these exhibit a trait known as Orbital Resonance, whereby the ratio between each moon's orbital period is almost an exact 4:2:1 ratio, meaning for every orbit Ganymede makes around Jupiter, Europa orbits twice, and Io orbits four times. The latter 3 moons are the target of the European Space Agency (ESA)'s Jupiter Icy Moons Explorer (JUICE) spacecraft."),
            new Entry(
                "Io",
                "The innermost moon of Jupiter, Io is a world of extremes. It has the highest surface gravity of any moon in the Solar System, the most geological activity of any object in the Solar System (with over 400 volcanoes), and the easiest name to type. Io's volcanism is caused by the stretch-and-squeeze exerted on it by Jupiter's gravity, sort of like how repeatedly squeezing a stress ball warms it up."),
            new Entry(
                "Europa",
                "The smallest Galilean moon, Europa is still interesting despite being the runt of the litter. Below its rocky surface lies a subsurface ocean, one of many believed to exist in some moons of gas giants in the Solar System. Europa Clipper, a NASA mission launched in 2024 and expected to arrive at Jupiter by 2030, aims to study Europa's subsurface ocean for signs of extraterrestrial life through upwards of 49 fly-bys."),
            new Entry(
                "Ganymede",
                "The largest moon in the entire Solar System. Ganymede is larger than the planet Mercury, which was so embarrassed by this fact it neglected to include itself in OrbSim. Despite being larger, though, it is considerably less dense, resulting in Mercury being more massive. So it's more massive than Mercury but also less massive than Mercury... this is confusing."),
            new Entry(
                "Callisto",
                "The outermost Galilean moon of Jupiter, Callisto is an absolute trooper. Pockmarked by the most amount of craterage in the entire Solar System, its appearance somewhat resembles a pancake covered in sugary sprinkles, at least to someone with severely degraded eyesight. Because of its incredibly rude exclusion from the Jupiter Moon Orbital Resonance Club (JMORC), it does not experience any tidal heating and as such is very icy."),
            new Entry(
                "Pluto",
                "Because of the tyranny of the International Astronomical Union, referring to Pluto as a planet is technically incorrect, but in all of our hearts it will forever remain true. Well, since it's classed as a 'Dwarf Planet' it still kind of is one, but it really just isn't the same. After its incredible distance, lack of sunlight, and minuscule number of visitors (just New Horizons in 2015), that was sort of all it had left. Ceres, another former planet which was subjected to a 'Dwarf' appendation, lies in the Asteroid Belt between Mars and Jupiter. Fascinatingly, the discovery of Pluto was a complete and utter fluke. Astronomers in the very early 20th century, due to the seemingly irregular motion of the orbital path of Neptune, believed that a ninth planet existed beyond Neptune's orbit, and astronomer Percival Lowell predicted its location. Clyde Tombaugh, at the time an amateur astronomer, followed Lowell's posthumous predictions and a year later discovered a planet in the predicted location. That planet was Pluto. It turned out that the believed orbit of Neptune was wrong, and its irregularity was due to faulty observation and mass estimation. Thereafter Pluto became the ninth planet, and in the early 2000s we began discovering many more planets just like Pluto in the Kuiper belt. To prevent kids in school from having to memorize a 17-word-long mnemonic device (there are now 9 dwarf planets known), the definition of a planet was restricted, and Pluto tragically lost its title. Due to the aforementioned distance, making it all the way to Pluto is an unenviable task."),
            new Entry(
                "?",
                "Wait, what is this?"),
        ]),
        new Section("Behind the Screens",
        [
            new Entry(
                "What is OrbSim?",
                "OrbSim is a 2D Spaceflight Simulator made in C# with the MonoGame library. In it, you control a spaceship in a massively scaled-down Solar System featuring real planets with immaculate, lifelike texturing. Through the use of orbital mechanics, you can fly your ship around the system to explore new worlds, hopefully without experiencing one of the many ways of violently exploding. OrbSim is designed to be played with a keyboard and mouse."),
            new Entry(
                "Who Made OrbSim?",
                "OrbSim was made by Benjamin Watson (me) for his senior Computer Science project at the University of Lynchburg, with the use of Google Antigravity and Gemini Hydrogen. The main goal of the making of OrbSim was to learn how to use agentic AI to build software and manage token usage. NONE of the Encyclopedia, art, or game design ideas/mechanics were AI-generated (you could probably tell that the art was all MS Paint with a laptop trackpad). However, most of the coding was done by Gemini Hydrogen, with considerable oversight. This is not, at least to me, some churned-out slop of use to no one. I think the whole thing has come together pretty nicely."),
            new Entry(
                "When Made OrbSim?",
                "Is that even English? OrbSim was developed in the fall of 2026, being completed in early December."),
            new Entry(
                "Why Made OrbSim?",
                "What does that even mean? Please stop interrogating me ._."),
            new Entry(
                "What are the Next Lottery Numbers?",
                "15, 18, 2, 19, 9, 13."),
            new Entry(
                "Similar Games",
                "If you enjoy OrbSim and want something with more depth, complexity, progression, and more of everything else, here's a list of some good spaceflight games cut from the same cloth. OUTER WILDS (2019) is just a genuinely incredible game, regardless of whether you're interested in spaceflight or not. I won't spoil it, please go play it if you haven't already. KERBAL SPACE PROGRAM (2015) is the reigning king of spaceflight simulation games. This game is made in homage, no, worship of KSP. Its sequel is... uh... just be like Take-Two and pretend like it never existed. SPACEFLIGHT SIMULATOR (2017) is basically 2D Kerbal Space Program, and is somewhat similar to OrbSim. I've never played it, personally, but I've heard it's very fun and has way, way, way more features and polish than this game.")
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
