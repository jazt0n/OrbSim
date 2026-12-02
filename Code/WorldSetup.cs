using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace OrbSim;

internal sealed class SolarSystemSetup
{
    public CelestialBody Sun { get; }
    public CelestialBody Venus { get; }
    public CelestialBody Earth { get; }
    public CelestialBody Moon { get; }
    public CelestialBody Mars { get; }
    public Asteroid Deimos { get; }
    public CelestialBody Jupiter { get; }
    public CelestialBody Io { get; }
    public CelestialBody Europa { get; }
    public CelestialBody Ganymede { get; }
    public CelestialBody Callisto { get; }
    public CelestialBody Pluto { get; }
    public Asteroid Comet { get; }
    public CelestialBody Mystery { get; }
    public List<CelestialBody> Bodies { get; }

    private SolarSystemSetup(
        CelestialBody sun,
        CelestialBody venus,
        CelestialBody earth,
        CelestialBody moon,
        CelestialBody mars,
        Asteroid deimos,
        CelestialBody jupiter,
        CelestialBody io,
        CelestialBody europa,
        CelestialBody ganymede,
        CelestialBody callisto,
        CelestialBody pluto,
        Asteroid comet,
        CelestialBody mystery)
    {
        Sun = sun;
        Venus = venus;
        Earth = earth;
        Moon = moon;
        Mars = mars;
        Deimos = deimos;
        Jupiter = jupiter;
        Io = io;
        Europa = europa;
        Ganymede = ganymede;
        Callisto = callisto;
        Pluto = pluto;
        Comet = comet;
        Mystery = mystery;
        Bodies = [sun, venus, earth, moon, mars, deimos, jupiter, io, europa, ganymede, callisto, pluto, comet, mystery];
    }

    public static SolarSystemSetup Create(GraphicsDevice graphicsDevice)
    {
        var sunSprite = LoadSpriteAsset(graphicsDevice, "Assets/sun.png", SimConstants.SunRadius * 2f);
        var venusSprite = LoadSpriteAsset(graphicsDevice, "Assets/venus.png", SimConstants.VenusRadius * 2f);
        var earthSprite = LoadSpriteAsset(graphicsDevice, "Assets/earth.png", SimConstants.EarthRadius * 2f);
        var moonSprite = LoadSpriteAsset(graphicsDevice, "Assets/moon.png", SimConstants.MoonRadius * 2f);
        var marsSprite = LoadSpriteAsset(graphicsDevice, "Assets/mars.png", SimConstants.MarsRadius * 2f);
        var deimosSprite = LoadSpriteAsset(graphicsDevice, "Assets/deimos.png", SimConstants.DeimosRadius * 2f);
        var jupiterSprite = LoadSpriteAsset(graphicsDevice, "Assets/jupiter.png", SimConstants.JupiterRadius * 2f);
        var ioSprite = LoadSpriteAsset(graphicsDevice, "Assets/io.png", SimConstants.IoRadius * 2f);
        var europaSprite = LoadSpriteAsset(graphicsDevice, "Assets/europa.png", SimConstants.EuropaRadius * 2f);
        var ganymedeSprite = LoadSpriteAsset(graphicsDevice, "Assets/ganymede.png", SimConstants.GanymedeRadius * 2f);
        var callistoSprite = LoadSpriteAsset(graphicsDevice, "Assets/callisto.png", SimConstants.CallistoRadius * 2f);
        var plutoSprite = LoadSpriteAsset(graphicsDevice, "Assets/pluto.png", SimConstants.PlutoRadius * 2f);
        var cometSprite = LoadSpriteAsset(graphicsDevice, "Assets/comet.png", SimConstants.CometRadius * 2f);
        var mysterySprite = LoadSpriteAsset(graphicsDevice, "Assets/9.png", SimConstants.MysteryRadius * 2f);

        var sun = new CelestialBody(
            "Sun",
            SimConstants.SunRadius,
            SimConstants.GmSun,
            0f,
            SimConstants.SunGroundFadeAltitude,
            float.PositiveInfinity,
            sunSprite);

        double venusR = SimConstants.VenusOrbitRadius;
        double venusAngularSpeed = -Math.Sqrt(SimConstants.GmSun / (venusR * venusR * venusR));
        float venusSoi = (float)(venusR * Math.Pow(SimConstants.GmVenus / (3.0 * SimConstants.GmSun), 1.0 / 3.0));

        var venus = new CelestialBody(
            "Venus",
            SimConstants.VenusRadius,
            SimConstants.GmVenus,
            SimConstants.VenusAtmosphereThickness,
            SimConstants.VenusGroundFadeAltitude,
            venusSoi,
            venusSprite,
            sun,
            venusR,
            venusAngularSpeed,
            atmosphereDensityScale: SimConstants.VenusAtmosphereDensityScale,
            atmosphereSkyColor: new Color(215, 185, 105),
            rotationSpeed: -SimConstants.DefaultBodyRotationSpeed);

        double earthR = SimConstants.EarthOrbitRadius;
        double earthAngularSpeed = -Math.Sqrt(SimConstants.GmSun / (earthR * earthR * earthR));
        float earthSoi = (float)(earthR * Math.Pow(SimConstants.GmEarth / (3.0 * SimConstants.GmSun), 1.0 / 3.0));

        var earth = new CelestialBody(
            "Earth",
            SimConstants.EarthRadius,
            SimConstants.GmEarth,
            SimConstants.AtmosphereThickness,
            SimConstants.EarthGroundFadeAltitude,
            earthSoi,
            earthSprite,
            sun,
            earthR,
            earthAngularSpeed,
            atmosphereDensityScale: 1f,
            atmosphereSkyColor: new Color(42, 118, 210),
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed);

        double moonR = SimConstants.MoonOrbitRadius;
        double moonAngularSpeed = -Math.Sqrt(SimConstants.GmEarth / (moonR * moonR * moonR));
        float moonSoi = (float)(moonR * Math.Pow(SimConstants.GmMoon / (3.0 * SimConstants.GmEarth), 1.0 / 3.0));

        var moon = new CelestialBody(
            "Moon",
            SimConstants.MoonRadius,
            SimConstants.GmMoon,
            0f,
            SimConstants.MoonGroundFadeAltitude,
            moonSoi,
            moonSprite,
            earth,
            moonR,
            moonAngularSpeed,
            rotationSpeed: moonAngularSpeed);

        double marsR = SimConstants.MarsOrbitRadius;
        double marsAngularSpeed = -Math.Sqrt(SimConstants.GmSun / (marsR * marsR * marsR));
        float marsSoi = (float)(marsR * Math.Pow(SimConstants.GmMars / (3.0 * SimConstants.GmSun), 1.0 / 3.0));

        var mars = new CelestialBody(
            "Mars",
            SimConstants.MarsRadius,
            SimConstants.GmMars,
            SimConstants.MarsAtmosphereThickness,
            SimConstants.MarsGroundFadeAltitude,
            marsSoi,
            marsSprite,
            sun,
            marsR,
            marsAngularSpeed,
            atmosphereDensityScale: SimConstants.MarsAtmosphereDensityScale,
            atmosphereSkyColor: new Color(150, 76, 52),
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed);

        var deimos = CreateAsteroid("Deimos", SimConstants.DeimosRadius, SimConstants.GmDeimos, SimConstants.DeimosOrbitRadius, deimosSprite, mars);

        double jupiterR = SimConstants.JupiterOrbitRadius;
        double jupiterAngularSpeed = -Math.Sqrt(SimConstants.GmSun / (jupiterR * jupiterR * jupiterR));
        float jupiterSoi = MathF.Min(
            SimConstants.JupiterMaxSoi,
            (float)(jupiterR * Math.Pow(SimConstants.GmJupiter / (3.0 * SimConstants.GmSun), 1.0 / 3.0)));

        var jupiter = new CelestialBody(
            "Jupiter",
            SimConstants.JupiterRadius,
            SimConstants.GmJupiter,
            SimConstants.JupiterAtmosphereThickness,
            SimConstants.JupiterGroundFadeAltitude,
            jupiterSoi,
            jupiterSprite,
            sun,
            jupiterR,
            jupiterAngularSpeed,
            atmosphereDensityScale: SimConstants.JupiterAtmosphereDensityScale,
            atmosphereSkyColor: new Color(205, 145, 95),
            explodeOnContact: true,
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed);

        var io = CreateMoon("Io", SimConstants.IoRadius, SimConstants.GmIo, SimConstants.IoOrbitRadius, ioSprite, jupiter);
        var europa = CreateMoon("Europa", SimConstants.EuropaRadius, SimConstants.GmEuropa, SimConstants.EuropaOrbitRadius, europaSprite, jupiter);
        var ganymede = CreateMoon("Ganymede", SimConstants.GanymedeRadius, SimConstants.GmGanymede, SimConstants.GanymedeOrbitRadius, ganymedeSprite, jupiter);
        var callisto = CreateMoon("Callisto", SimConstants.CallistoRadius, SimConstants.GmCallisto, SimConstants.CallistoOrbitRadius, callistoSprite, jupiter);

        double plutoR = SimConstants.PlutoOrbitRadius;
        double plutoAngularSpeed = -Math.Sqrt(SimConstants.GmSun / (plutoR * plutoR * plutoR));
        float plutoSoi = (float)(plutoR * Math.Pow(SimConstants.GmPluto / (3.0 * SimConstants.GmSun), 1.0 / 3.0));

        var pluto = new CelestialBody(
            "Pluto",
            SimConstants.PlutoRadius,
            SimConstants.GmPluto,
            0f,
            SimConstants.PlutoGroundFadeAltitude,
            plutoSoi,
            plutoSprite,
            sun,
            plutoR,
            plutoAngularSpeed,
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed);

        double cometA = SimConstants.CometSemiMajorAxis;
        double cometAngularSpeed = -Math.Sqrt(SimConstants.GmSun / (cometA * cometA * cometA));
        var comet = new Asteroid(
            "Comet",
            SimConstants.CometRadius,
            SimConstants.GmComet,
            SimConstants.CometSoi,
            cometSprite,
            sun,
            cometA,
            cometAngularSpeed,
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed * 1.4,
            orbitEccentricity: SimConstants.CometEccentricity,
            orbitArgumentOfPeriapsis: SimConstants.CometArgumentOfPeriapsis)
        {
            OrbitAngle = 0.85
        };
        comet.UpdateOrbitState();

        var mystery = new CelestialBody(
            "?",
            SimConstants.MysteryRadius,
            SimConstants.GmMystery,
            0f,
            SimConstants.JupiterGroundFadeAltitude,
            SimConstants.MysterySoi,
            mysterySprite)
        {
            PositionD = new Vec2d(SimConstants.MysteryPositionX, SimConstants.MysteryPositionY)
        };

        return new SolarSystemSetup(sun, venus, earth, moon, mars, deimos, jupiter, io, europa, ganymede, callisto, pluto, comet, mystery);
    }

    private static Asteroid CreateAsteroid(
        string name,
        float radius,
        double gm,
        double orbitRadius,
        SpriteAsset sprite,
        CelestialBody parent)
    {
        double angularSpeed = -Math.Sqrt(parent.Gm / (orbitRadius * orbitRadius * orbitRadius));
        float soi = (float)(orbitRadius * Math.Pow(gm / (3.0 * parent.Gm), 1.0 / 3.0));
        return new Asteroid(
            name,
            radius,
            gm,
            soi,
            sprite,
            parent,
            orbitRadius,
            angularSpeed,
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed);
    }

    private static CelestialBody CreateMoon(
        string name,
        float radius,
        double gm,
        double orbitRadius,
        SpriteAsset sprite,
        CelestialBody parent,
        float groundFadeAltitude = SimConstants.GalileanGroundFadeAltitude)
    {
        double angularSpeed = -Math.Sqrt(parent.Gm / (orbitRadius * orbitRadius * orbitRadius));
        float soi = (float)(orbitRadius * Math.Pow(gm / (3.0 * parent.Gm), 1.0 / 3.0));
        return new CelestialBody(
            name,
            radius,
            gm,
            0f,
            groundFadeAltitude,
            soi,
            sprite,
            parent,
            orbitRadius,
            angularSpeed,
            rotationSpeed: SimConstants.DefaultBodyRotationSpeed);
    }

    public void ResetPositions()
    {
        for (int i = 0; i < Bodies.Count; i++)
            Bodies[i].RotationAngle = 0.0;

        Sun.PositionD = Vec2d.Zero;
        Sun.VelocityD = Vec2d.Zero;

        Venus.OrbitAngle = -Math.PI * 0.75;
        Venus.UpdateOrbitState();

        Earth.OrbitAngle = -Math.PI * 0.5;
        Earth.UpdateOrbitState();

        Moon.OrbitAngle = -Math.PI * 0.25;
        Moon.UpdateOrbitState();

        Mars.OrbitAngle = -Math.PI * 0.35;
        Mars.UpdateOrbitState();

        Deimos.OrbitAngle = 1.1;
        Deimos.UpdateOrbitState();

        Jupiter.OrbitAngle = Math.PI * 0.65;
        Jupiter.UpdateOrbitState();

        Io.OrbitAngle = 0.2;
        Io.UpdateOrbitState();

        Europa.OrbitAngle = 1.9;
        Europa.UpdateOrbitState();

        Ganymede.OrbitAngle = 3.5;
        Ganymede.UpdateOrbitState();

        Callisto.OrbitAngle = 5.1;
        Callisto.UpdateOrbitState();

        Pluto.OrbitAngle = Math.PI * 0.15;
        Pluto.UpdateOrbitState();
    }

    public static SpriteAsset LoadSpriteAsset(
        GraphicsDevice graphicsDevice,
        string relativePath,
        float targetWorldExtent,
        bool useHeightAsExtent = false)
    {
        using var stream = TitleContainer.OpenStream(relativePath);
        var texture = Texture2D.FromStream(graphicsDevice, stream);

        var rawPixels = new Color[texture.Width * texture.Height];
        texture.GetData(rawPixels);
        var premulPixels = new Color[rawPixels.Length];

        int minX = texture.Width;
        int minY = texture.Height;
        int maxX = -1;
        int maxY = -1;

        for (int y = 0; y < texture.Height; y++)
        {
            for (int x = 0; x < texture.Width; x++)
            {
                int idx = y * texture.Width + x;
                Color c = rawPixels[idx];
                if (c.A > 10)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }

                // Premultiply alpha so BlendState.AlphaBlend renders crisp anti-aliased edges.
                if (c.A is > 0 and < 255)
                {
                    float a = c.A / 255f;
                    premulPixels[idx] = new Color(
                        (byte)(c.R * a),
                        (byte)(c.G * a),
                        (byte)(c.B * a),
                        c.A);
                }
                else
                {
                    premulPixels[idx] = c;
                }
            }
        }

        texture.SetData(premulPixels);

        float opaqueWidth = Math.Max(1, maxX - minX + 1);
        float opaqueHeight = Math.Max(1, maxY - minY + 1);
        float extentPx = useHeightAsExtent ? opaqueHeight : MathF.Max(opaqueWidth, opaqueHeight);
        Vector2 origin = new(0.5f * (minX + maxX), 0.5f * (minY + maxY));

        return new SpriteAsset(texture, rawPixels, origin, targetWorldExtent / extentPx, maxY);
    }
}
