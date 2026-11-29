using UnityEngine;
using UnityEngine.Rendering;

// Builds one of the three realms at runtime (geometry, lights, fog, weather).
public static partial class MapBuilder
{
    static Transform root;
    static System.Random rnd;

    static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

    public static void Build(int map)
    {
        if (root != null) Object.Destroy(root.gameObject);
        root = new GameObject("World").transform;
        rnd = new System.Random(7 + map * 31);
        switch (map)
        {
            case 1: Frostveil(); break;
            case 2: Stormspire(); break;
            case 3: Emberhold(); break;
            case 4: UndyingThrone(); break;
            default: Colosseum(); break;
        }
        Polish(map);
        BuildJourney(map);
        WorldUV.ApplyAll(root);
        CrystalPass(root);
        // Invisible boundary so nobody leaves the arena.
        for (int i = 0; i < 24; i++)
        {
            float a = (i + 0.5f) / 24f * Mathf.PI * 2f;
            var pos = new Vector3(Mathf.Cos(a) * 29.5f, 4f, Mathf.Sin(a) * 29.5f);
            var w = new GameObject("Boundary").AddComponent<BoxCollider>();
            w.transform.SetParent(root, false);
            w.transform.position = pos;
            w.transform.rotation = Quaternion.LookRotation(-new Vector3(pos.x, 0, pos.z).normalized);
            w.size = new Vector3(8.5f, 8f, 1.5f);
        }
    }

    // ------------------------------------------------------------------ shared helpers
    static void Atmosphere(Color sky, Color equator, Color ground, Color fog, float fogDensity, Color sunColor, float sunIntensity, Vector3 sunEuler)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sky * 1.45f;
        RenderSettings.ambientEquatorColor = equator * 1.35f;
        RenderSettings.ambientGroundColor = ground;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = fog;
        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = fog; }
        var A = GameAssets.I;
        if (A != null && A.sky != null && cam != null)
        {
            // procedural sky with a real sun disc, tinted to blend into the realm's fog at the horizon
            var m = new Material(A.sky);
            m.SetColor("_SkyTint", Color.Lerp(fog, sky, 0.5f));
            m.SetColor("_GroundColor", fog);
            m.SetFloat("_AtmosphereThickness", 0.75f);
            m.SetFloat("_Exposure", 0.55f);
            m.SetFloat("_SunSize", 0.035f);
            RenderSettings.skybox = m;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        var sunGo = new GameObject("Sun");
        sunGo.transform.SetParent(root, false);
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = sunColor;
        sun.intensity = sunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;
        sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
        sunGo.transform.rotation = Quaternion.Euler(sunEuler);
        RenderSettings.sun = sun;
        lastSunColor = sunColor; lastSunEuler = sunEuler; lastFog = fog;
    }

    static Color lastSunColor, lastFog;
    static Vector3 lastSunEuler;

    // ------------------------------------------------------------------ cinematic lighting pass (all realms)
    static void Polish(int map)
    {
        var A = GameAssets.I;
        // 1) Rim / back light opposite the sun: separates the characters from the background.
        var rimGo = new GameObject("RimLight");
        rimGo.transform.SetParent(root, false);
        rimGo.transform.rotation = Quaternion.Euler(18f, lastSunEuler.y + 180f, 0f);
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.color = map == 1 ? new Color(1f, 0.78f, 0.6f) : map == 2 ? new Color(0.75f, 0.6f, 1f) : new Color(0.45f, 0.6f, 1f);
        rim.intensity = map == 1 ? 0.45f : 0.6f;
        rim.shadows = LightShadows.None;

        // 2) Reflection probe so metal armour and wet stone reflect the realm instead of looking flat.
        var probeGo = new GameObject("ReflectionProbe");
        probeGo.transform.SetParent(root, false);
        probeGo.transform.position = new Vector3(0, 3f, 0);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.size = new Vector3(90, 40, 90);
        probe.resolution = 128;
        probe.intensity = 0.75f;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor; // don't mirror the sun disc on glossy floors
        probe.backgroundColor = lastFog * 0.7f;
        probe.boxProjection = false;
        probeGo.AddComponent<ProbeRefresher>();

        // 3) Distant mountain ranges in layers, fading into the fog (Stormspire already has its peaks).
        if (map != 2)
        {
            var rock = map == 1 ? A.frostStone : A.obsidian;
            for (int layer = 0; layer < 2; layer++)
            {
                int n = layer == 0 ? 16 : 22;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + R(-0.3f, 0.3f)) / n * Mathf.PI * 2f;
                    float r = layer == 0 ? R(52f, 64f) : R(72f, 95f);
                    float hgt = layer == 0 ? R(14f, 30f) : R(30f, 60f);
                    float wdt = R(14f, 26f);
                    var peak = Deco(PrimitiveType.Cube, root, Polar(a, r, hgt * 0.35f), new Vector3(wdt, hgt, wdt * 0.8f), rock,
                        new Vector3(R(-10f, 10f), a * -Mathf.Rad2Deg + R(-20f, 20f), 45f + R(-8f, 8f)));
                    peak.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    if (map == 1 && layer == 1) // snow caps
                        Deco(PrimitiveType.Cube, root, peak.position + Vector3.up * hgt * 0.32f, new Vector3(wdt * 0.45f, hgt * 0.22f, wdt * 0.38f), A.snow, peak.eulerAngles);
                    if (map == 0 && rnd.NextDouble() < 0.3) // lava seams glowing on far ridges
                        Deco(PrimitiveType.Cube, root, peak.position + Vector3.up * R(-2f, hgt * 0.25f), new Vector3(R(0.6f, 1.4f), hgt * 0.5f, R(0.6f, 1.4f)), A.fire, new Vector3(R(-15, 15), R(0, 360), R(-15, 15)));
                }
            }
        }

        // 4) Low ground mist drifting through the arena.
        if (A.mist != null)
        {
            var go = new GameObject("GroundMist");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0, 0.6f, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 10f; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(7f, 14f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var mc = Color.Lerp(lastFog, Color.white, map == 1 ? 0.5f : 0.25f);
            main.startColor = new Color(mc.r, mc.g, mc.b, map == 1 ? 0.16f : 0.11f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 9f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(56, 0.6f, 56);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = A.mist;
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sortingFudge = 10f;
            go.AddComponent<FollowPlayer>();
            ps.Play();
        }

        // 5) Shafts of light falling through the haze, angled along the sun.
        if (A.shaft != null)
        {
            var sunRot = Quaternion.Euler(lastSunEuler);
            var down = sunRot * Vector3.forward; // direction the light travels
            int count = map == 2 ? 4 : 6;
            var sc = Color.Lerp(lastSunColor, Color.white, 0.2f);
            for (int i = 0; i < count; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                var foot = Polar(a, R(6f, 20f), 0f);
                float len = R(30f, 45f);
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = "LightShaft";
                go.transform.SetParent(root, false);
                go.transform.position = foot - down * len * 0.5f;
                go.transform.localScale = new Vector3(R(3f, 6f), len, 1f);
                var rr = go.GetComponent<Renderer>();
                rr.sharedMaterial = A.shaft;
                rr.shadowCastingMode = ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_TintColor", new Color(sc.r, sc.g, sc.b, map == 1 ? 0.07f : 0.09f));
                rr.SetPropertyBlock(mpb);
                var bb = go.AddComponent<AxisBillboard>();
                bb.axis = -down;
            }
        }
    }

    // Swap every crystal-material cube for a faceted hexagonal crystal (same bounds, so colliders still fit).
    static Mesh crystalMesh;
    static void CrystalPass(Transform r)
    {
        var mat = GameAssets.I.crystal;
        if (mat == null) return;
        if (crystalMesh == null)
        {
            var rings = new System.Collections.Generic.List<WeaponMesh.Ring>
            {
                new WeaponMesh.Ring(-0.5f, WeaponMesh.Circle(0.42f, 6)),
                new WeaponMesh.Ring(0.18f, WeaponMesh.Circle(0.5f, 6)),
                new WeaponMesh.Ring(0.5f, WeaponMesh.Circle(0.02f, 6)),
            };
            var m = Object.Instantiate(WeaponMesh.Loft("crystalZ", rings, false));
            var v = m.vertices; var n = m.normals;
            for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(v[i].x, v[i].z, -v[i].y); n[i] = new Vector3(n[i].x, n[i].z, -n[i].y); } // +Z -> +Y
            m.vertices = v; m.normals = n; m.RecalculateBounds(); m.RecalculateTangents();
            crystalMesh = m;
        }
        foreach (var mr in r.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr.sharedMaterial != mat) continue;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Cube")) mf.sharedMesh = crystalMesh;
        }
    }

    static Transform Deco(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.transform.eulerAngles = euler;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g.transform;
    }

    static Transform Solid(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.transform.eulerAngles = euler;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g.transform;
    }

    static Light PointLight(Vector3 pos, Color c, float range, float intensity, bool flicker, float flickerAmount = 0.6f, bool shadows = false)
    {
        var lgo = new GameObject("Light");
        lgo.transform.SetParent(root, false);
        lgo.transform.position = pos;
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
        l.shadows = shadows ? LightShadows.Hard : LightShadows.None;
        if (flicker) { var f = lgo.AddComponent<Flicker>(); f.baseIntensity = intensity; f.amount = flickerAmount; }
        return l;
    }

    static Vector3 Polar(float angle, float radius, float y = 0f) => new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);

    static void Ground(Material mat, bool visible = true)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(root, false);
        ground.transform.localScale = new Vector3(30, 1, 30);
        ground.GetComponent<Renderer>().sharedMaterial = mat;
        ground.GetComponent<Renderer>().enabled = visible;
    }

    // Particle flame (soft additive sprites rising, cooling from yellow to deep red).
    public static ParticleSystem Flame(Vector3 pos, float size, Color tint, Transform parent = null)
    {
        var go = new GameObject("Flame");
        go.transform.SetParent(parent != null ? parent : root, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * size, 1.4f * size);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 1.05f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        var em = ps.emission; em.rateOverTime = 55f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = size * 0.32f; sh.rotation = new Vector3(-90f, 0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.Lerp(Color.white, tint, 0.35f), 0f), new GradientColorKey(tint, 0.25f), new GradientColorKey(tint * 0.55f, 0.7f), new GradientColorKey(tint * 0.18f, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f * size; noise.frequency = 1.6f; noise.scrollSpeed = 1.2f; noise.quality = ParticleSystemNoiseQuality.Low;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = GameAssets.I.ember != null ? GameAssets.I.ember : GameAssets.I.trail;
        r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    // Snow / embers / rain as a simple particle system parented to the world.
    static void Weather(Color color, float rate, float size, Vector3 velocity, bool stretch, float lifetime = 6f, Material mat = null)
    {
        var go = new GameObject("Weather");
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(0, 16f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.duration = 5f;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.maxParticles = 3000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.prewarm = true;
        var em = ps.emission; em.rateOverTime = rate;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(70, 1, 70);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(velocity.x - 0.6f, velocity.x + 0.6f);
        vel.y = new ParticleSystem.MinMaxCurve(velocity.y * 1.2f, velocity.y * 0.8f);
        vel.z = new ParticleSystem.MinMaxCurve(velocity.z - 0.6f, velocity.z + 0.6f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat != null ? mat : GameAssets.I.mist != null ? GameAssets.I.mist : GameAssets.I.trail; // soft round sprites, not squares
        go.AddComponent<FollowPlayer>();
        if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f; }
        ps.Play();
    }

    // ------------------------------------------------------------------ Realm 1: Cinder Colosseum
    static void Colosseum()
    {
        var A = GameAssets.I;
        Atmosphere(new Color(0.32f, 0.22f, 0.3f), new Color(0.3f, 0.16f, 0.1f), new Color(0.06f, 0.04f, 0.04f),
            new Color(0.2f, 0.1f, 0.08f), 0.016f, new Color(1f, 0.62f, 0.42f), 1.15f, new Vector3(38f, -35f, 0f));

        Ground(A.ashGround);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.005f, 0), new Vector3(46, 0.005f, 46), A.arenaFloor);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.012f, 0), new Vector3(14, 0.005f, 14), A.stone);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.018f, 0), new Vector3(3, 0.005f, 3), A.rune);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.022f, 0), new Vector3(2.6f, 0.005f, 2.6f), A.darkStone); // glowing ring, not a blown-out disc
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.026f, 0), new Vector3(0.5f, 0.005f, 0.5f), A.rune);

        for (int i = 0; i < 48; i++)
        {
            float a = i / 48f * Mathf.PI * 2f;
            var t = Deco(PrimitiveType.Cube, root, Polar(a, 21f, 0.02f), new Vector3(0.14f, 0.02f, 1.2f), A.rune);
            t.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
        }
        // radial cracks of fire
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f + 0.2f;
            var t = Deco(PrimitiveType.Cube, root, Polar(a, 11f, 0.022f), new Vector3(0.09f, 0.02f, 6f), A.rune);
            t.rotation = Quaternion.LookRotation(Polar(a, 1f));
        }

        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f + 0.1f;
            var pos = Polar(a, 25f);
            bool broken = i % 4 == 1;
            float hgt = broken ? R(2.5f, 4f) : 9f;
            var p = Solid(PrimitiveType.Cylinder, root, pos + Vector3.up * hgt * 0.5f, new Vector3(1.8f, hgt * 0.5f, 1.8f), A.stone);
            if (broken) p.rotation = Quaternion.Euler(R(-6f, 6f), R(0, 360f), R(-6f, 6f));
            Solid(PrimitiveType.Cube, root, pos + Vector3.up * 0.4f, new Vector3(2.6f, 0.8f, 2.6f), A.darkStone);
            if (!broken) Solid(PrimitiveType.Cube, root, pos + Vector3.up * (hgt + 0.4f), new Vector3(2.6f, 0.8f, 2.6f), A.darkStone);
            else Deco(PrimitiveType.Cube, root, pos + new Vector3(1.8f, 0.4f, 0.6f), new Vector3(1.2f, 0.8f, 0.9f), A.stone, new Vector3(R(0, 90), R(0, 90), R(0, 90)));
            // hanging chains of rune light on intact pillars
            if (!broken) Deco(PrimitiveType.Cube, root, pos + Vector3.up * 6f - pos.normalized * 0.92f, new Vector3(0.3f, 1.4f, 0.05f), A.rune, new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0));
        }

        for (int i = 0; i < 20; i++)
        {
            float a = (i + 0.5f) / 20 * Mathf.PI * 2f;
            var pos = Polar(a, 31f);
            float hgt = 6f + Mathf.PerlinNoise(i * 0.7f, 0.3f) * 6f;
            var w = Solid(PrimitiveType.Cube, root, pos + Vector3.up * hgt * 0.5f, new Vector3(10.5f, hgt, 2.5f), A.darkStone);
            w.rotation = Quaternion.LookRotation(-pos.normalized);
            // spectator stands
            var s = Deco(PrimitiveType.Cube, root, Polar(a, 34f, hgt + 1.5f), new Vector3(10.5f, 3f, 4f), A.stone);
            s.rotation = w.rotation;
        }

        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f + Mathf.PI / 8f;
            var pos = Polar(a, 19f);
            Solid(PrimitiveType.Cylinder, root, pos + Vector3.up * 0.7f, new Vector3(0.5f, 0.7f, 0.5f), A.iron);
            Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * 1.5f, new Vector3(1.3f, 0.15f, 1.3f), A.iron);
            Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * 1.62f, new Vector3(1.05f, 0.04f, 1.05f), A.rune); // glowing coals
            Flame(pos + Vector3.up * 1.62f, 0.75f, new Color(1f, 0.55f, 0.18f));
            PointLight(pos + Vector3.up * 2.6f, new Color(1f, 0.5f, 0.15f), 13f, 2.6f, true, 0.6f, i % 2 == 0);
        }

        // Monument: a colossal broken sword planted at the north edge
        var mon = new GameObject("Monument").transform; mon.SetParent(root);
        mon.position = new Vector3(0, 0, 28); mon.rotation = Quaternion.Euler(8, 0, -6);
        foreach (var (pos, sc, m, sph) in new[]
        {
            (new Vector3(0, 7, 0), new Vector3(2.2f, 14, 0.5f), A.iron, false),
            (new Vector3(0, 14.2f, 0), new Vector3(7, 1.0f, 1.0f), A.darkStone, false),
            (new Vector3(0, 16.5f, 0), new Vector3(0.9f, 3.6f, 0.9f), A.darkStone, false),
            (new Vector3(0, 18.6f, 0), new Vector3(1.6f, 1.6f, 1.6f), A.rune, true),
        })
        {
            var g = GameObject.CreatePrimitive(sph ? PrimitiveType.Sphere : PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(mon, false); g.transform.localPosition = pos; g.transform.localScale = sc;
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        for (int i = 0; i < 26; i++)
        {
            float a = i / 26f * Mathf.PI * 2f;
            float r = R(55f, 85f), hgt = R(18f, 53f);
            Deco(PrimitiveType.Cube, root, Polar(a, r, hgt * 0.4f), new Vector3(R(14, 24), hgt, 12f), A.darkStone, new Vector3(R(-6, 6), R(0, 360), R(-5, 5)));
        }
        // distant volcano glow
        for (int i = 0; i < 3; i++)
            Deco(PrimitiveType.Sphere, root, Polar(1.3f + i * 2.1f, 90f, R(2, 8)), new Vector3(30, 8, 30), A.fire);

        Weather(new Color(1f, 0.45f, 0.12f, 1f), 70f, 0.16f, new Vector3(0.6f, 0.9f, 0.3f), false, 8f, GameAssets.I.ember); // rising embers
        var w0 = root.Find("Weather"); w0.position = new Vector3(0, -1f, 0);
    }

    // ------------------------------------------------------------------ Realm 4: Emberhold, the burnt capital
    static void Emberhold()
    {
        var A = GameAssets.I;
        Atmosphere(new Color(0.36f, 0.26f, 0.24f), new Color(0.34f, 0.2f, 0.13f), new Color(0.06f, 0.05f, 0.04f),
            new Color(0.25f, 0.16f, 0.12f), 0.014f, new Color(1f, 0.58f, 0.36f), 1.05f, new Vector3(20f, -120f, 0f));

        Ground(A.ashGround);
        // the great plaza: dressed flagstones with a raised central dais
        Deco(PrimitiveType.Cube, root, new Vector3(0, 0.01f, 0), new Vector3(54f, 0.02f, 54f), A.arenaFloor);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.06f, 0), new Vector3(16f, 0.06f, 16f), A.stone);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.13f, 0), new Vector3(9f, 0.02f, 9f), A.darkStone);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.145f, 0), new Vector3(1.2f, 0.01f, 1.2f), A.rune);
        for (int i = 0; i < 4; i++) // gutters of old embers running out of the dais
        {
            float a = i / 4f * Mathf.PI * 2f + Mathf.PI / 4f;
            var t = Deco(PrimitiveType.Cube, root, Polar(a, 14f, 0.025f), new Vector3(0.08f, 0.02f, 10f), A.rune);
            t.rotation = Quaternion.LookRotation(Polar(a, 1f));
        }

        // colonnade of the old palace forum
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f;
            var pos = Polar(a, 21.5f);
            bool broken = i % 5 == 2;
            float hgt = broken ? R(2f, 4.5f) : 8.5f;
            Solid(PrimitiveType.Cube, root, pos + Vector3.up * 0.35f, new Vector3(2.1f, 0.7f, 2.1f), A.darkStone, new Vector3(0, -a * Mathf.Rad2Deg, 0));
            var col = Solid(PrimitiveType.Cylinder, root, pos + Vector3.up * (0.7f + hgt * 0.5f), new Vector3(1.4f, hgt * 0.5f, 1.4f), A.stone);
            if (broken) { col.rotation = Quaternion.Euler(R(-5, 5), 0, R(-5, 5)); Deco(PrimitiveType.Cylinder, root, pos + Polar(a + 1.2f, 2.4f, 0.6f), new Vector3(1.3f, 1.8f, 1.3f), A.stone, new Vector3(90, R(0, 180), 0)); }
            else Deco(PrimitiveType.Cube, root, pos + Vector3.up * (hgt + 1.1f), new Vector3(2.3f, 0.8f, 2.3f), A.darkStone, new Vector3(0, -a * Mathf.Rad2Deg, 0));
            if (!broken && i % 2 == 0) // lintel to the next column
            {
                var next = Polar((i + 1) / 16f * Mathf.PI * 2f, 21.5f);
                var mid = (pos + next) * 0.5f + Vector3.up * (hgt + 1.6f);
                var l = Deco(PrimitiveType.Cube, root, mid, new Vector3(1.3f, 0.7f, Vector3.Distance(pos, next) + 1.6f), A.darkStone);
                l.rotation = Quaternion.LookRotation(next - pos);
            }
        }

        // burnt townhouses ringing the plaza
        for (int i = 0; i < 22; i++)
        {
            float a = (i + 0.5f) / 22f * Mathf.PI * 2f;
            if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 12f) continue; // keep the bell tower clear
            float r = R(31f, 36f);
            var pos = Polar(a, r);
            bool ruin = rnd.NextDouble() < 0.35;
            float hgt = ruin ? R(3f, 5f) : R(7f, 11f), wdt = R(6.5f, 9f), dep = R(6f, 8f);
            var rot = Quaternion.LookRotation(-pos.normalized);
            var body = Solid(PrimitiveType.Cube, root, pos + Vector3.up * hgt * 0.5f, new Vector3(wdt, hgt, dep), rnd.NextDouble() < 0.5 ? A.darkStone : A.stone);
            body.rotation = rot;
            if (!ruin)
            {
                // pitched roof: two slabs leaning together, with charred rafters showing through
                for (int s = -1; s <= 1; s += 2)
                {
                    var slab = Deco(PrimitiveType.Cube, root, pos + Vector3.up * (hgt + 1.3f) + rot * Vector3.right * (s * wdt * 0.25f), new Vector3(wdt * 0.6f, 0.3f, dep + 0.6f), A.bark);
                    slab.rotation = rot * Quaternion.Euler(0, 0, -s * 35f);
                }
                // dark windows
                for (int k = -1; k <= 1; k++)
                    Deco(PrimitiveType.Cube, root, pos + rot * new Vector3(k * wdt * 0.28f, 0, -dep * 0.5f - 0.02f) + Vector3.up * (hgt * 0.62f), new Vector3(0.9f, 1.5f, 0.05f), A.obsidian).rotation = rot;
            }
            else
            {
                for (int k = 0; k < 3; k++)
                    Deco(PrimitiveType.Cube, root, pos + rot * new Vector3(R(-wdt * 0.6f, wdt * 0.6f), 0, -dep * 0.6f - R(0.5f, 2.5f)) + Vector3.up * R(0.2f, 0.6f),
                        new Vector3(R(0.8f, 1.8f), R(0.5f, 1.2f), R(0.8f, 1.6f)), A.stone, new Vector3(R(0, 40), R(0, 360), R(0, 40)));
                Flame(pos + rot * new Vector3(R(-2f, 2f), 0, -dep * 0.3f) + Vector3.up * hgt, R(0.6f, 1.1f), new Color(1f, 0.5f, 0.15f));
            }
        }

        // the great bell tower to the north
        var tower = new Vector3(0, 0, 33f);
        Solid(PrimitiveType.Cube, root, tower + Vector3.up * 1f, new Vector3(9f, 2f, 9f), A.darkStone);
        Solid(PrimitiveType.Cube, root, tower + Vector3.up * 11f, new Vector3(6f, 18f, 6f), A.darkStone);
        foreach (var c in new[] { new Vector3(-2.6f, 0, -2.6f), new Vector3(2.6f, 0, -2.6f), new Vector3(-2.6f, 0, 2.6f), new Vector3(2.6f, 0, 2.6f) })
            Deco(PrimitiveType.Cube, root, tower + c + Vector3.up * 23f, new Vector3(0.9f, 6f, 0.9f), A.stone);
        Deco(PrimitiveType.Cube, root, tower + Vector3.up * 26.4f, new Vector3(6.6f, 0.8f, 6.6f), A.darkStone);
        var spire = Deco(PrimitiveType.Cube, root, tower + Vector3.up * 29.5f, new Vector3(4.2f, 4.2f, 4.2f), A.bark, new Vector3(45, 45, 0));
        spire.localScale = new Vector3(3.2f, 5.2f, 3.2f);
        var bell = Deco(PrimitiveType.Sphere, root, tower + Vector3.up * 22.6f, new Vector3(3f, 3.4f, 3f), A.gold);
        bell.gameObject.AddComponent<Floater>().amp = 0.05f;
        PointLight(tower + Vector3.up * 21f + Vector3.back * 4f, new Color(1f, 0.6f, 0.3f), 18f, 2.2f, true, 0.3f);

        // ash censers that choke the city (iron bowls on tripods, smoking)
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f + Mathf.PI / 6f;
            var pos = Polar(a, 17f);
            for (int k = 0; k < 3; k++)
            {
                float b = k / 3f * Mathf.PI * 2f;
                Deco(PrimitiveType.Cylinder, root, pos + new Vector3(Mathf.Cos(b) * 0.45f, 0.9f, Mathf.Sin(b) * 0.45f), new Vector3(0.09f, 0.95f, 0.09f), A.iron, new Vector3(Mathf.Sin(b) * 14f, 0, -Mathf.Cos(b) * 14f));
            }
            Solid(PrimitiveType.Cylinder, root, pos + Vector3.up * 1.9f, new Vector3(1.4f, 0.25f, 1.4f), A.iron);
            Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * 2.12f, new Vector3(1.15f, 0.02f, 1.15f), A.rune);
            Flame(pos + Vector3.up * 2.1f, 0.55f, new Color(1f, 0.45f, 0.12f));
            Smoke(pos + Vector3.up * 2.6f, 1.2f);
            PointLight(pos + Vector3.up * 3f, new Color(1f, 0.5f, 0.18f), 11f, 2.2f, true, 0.5f, i % 3 == 0);
        }

        // the drowned king's statue, toppled across the forum
        var st = new Vector3(-11f, 0, 12f);
        Solid(PrimitiveType.Cube, root, st + Vector3.up * 1.2f, new Vector3(3.2f, 2.4f, 3.2f), A.darkStone, new Vector3(0, 30, 0));
        Deco(PrimitiveType.Cube, root, st + new Vector3(2.8f, 1f, -2.2f), new Vector3(1.6f, 4.2f, 1.2f), A.stone, new Vector3(0, 30, 78));
        Deco(PrimitiveType.Sphere, root, st + new Vector3(5.6f, 0.9f, -3.8f), new Vector3(1.6f, 1.8f, 1.6f), A.stone);

        // the dead city beyond the walls, layered into the haze
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 26; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) / 26f * Mathf.PI * 2f;
                float r = layer == 0 ? R(48f, 60f) : R(70f, 95f);
                float hgt = layer == 0 ? R(8f, 18f) : R(14f, 34f);
                var b = Deco(PrimitiveType.Cube, root, Polar(a, r, hgt * 0.5f), new Vector3(R(8, 16), hgt, R(8, 14)), A.darkStone, new Vector3(0, R(0, 360), 0));
                b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                if (rnd.NextDouble() < 0.25) Smoke(Polar(a, r, hgt + 1f), 3f);
            }

        Weather(new Color(0.62f, 0.58f, 0.55f, 0.7f), 260f, 0.07f, new Vector3(0.8f, -1.2f, 0.4f), false, 10f); // drifting ash
    }

    // ------------------------------------------------------------------ Realm 5: the Undying Throne, beneath Emberhold
    static void UndyingThrone()
    {
        var A = GameAssets.I;
        Atmosphere(new Color(0.24f, 0.16f, 0.07f), new Color(0.28f, 0.17f, 0.06f), new Color(0.07f, 0.04f, 0.01f),
            new Color(0.13f, 0.08f, 0.03f), 0.016f, new Color(1f, 0.78f, 0.45f), 0.75f, new Vector3(62f, 30f, 0f));

        Ground(A.obsidian, false);
        // a sea of molten gold far below the altar
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, -9f, 0), new Vector3(240f, 0.2f, 240f), A.fire).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // the altar: a great obsidian drum with a dressed-stone top
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, -4.5f, 0), new Vector3(58f, 4.5f, 58f), A.obsidian);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, -12f, 0), new Vector3(44f, 4f, 44f), A.obsidian);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.005f, 0), new Vector3(55f, 0.01f, 55f), A.darkStone);
        foreach (var r in new[] { 6f, 12.5f, 19f })
        {
            int n = Mathf.RoundToInt(r * 2.5f);
            for (int i = 0; i < n; i++)
            {
                if (i % 5 == 4) continue;
                float a = i / (float)n * Mathf.PI * 2f;
                var t = Deco(PrimitiveType.Cube, root, Polar(a, r, 0.02f), new Vector3(0.1f, 0.02f, 2f * Mathf.PI * r / n * 0.8f), A.rune);
                t.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
            }
        }
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.03f, 0), new Vector3(4f, 0.02f, 4f), A.gold);
        Flame(new Vector3(0, 0.1f, 0), 0.9f, new Color(1f, 0.75f, 0.3f)); // the Flame itself, small and waiting
        PointLight(new Vector3(0, 2f, 0), new Color(1f, 0.7f, 0.3f), 14f, 2.6f, true, 0.4f, true);

        // the Godflame pillars, banded in gold
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f + 0.15f;
            var pos = Polar(a, 24.5f);
            bool cracked = i % 4 == 1;
            float hgt = cracked ? R(5f, 8f) : 14f;
            Solid(PrimitiveType.Cube, root, pos + Vector3.up * 0.5f, new Vector3(2.6f, 1f, 2.6f), A.obsidian, new Vector3(0, -a * Mathf.Rad2Deg, 0));
            Solid(PrimitiveType.Cylinder, root, pos + Vector3.up * (1f + hgt * 0.5f), new Vector3(1.6f, hgt * 0.5f, 1.6f), A.stone);
            for (int k = 1; k <= 3; k++)
                if (k * 4f < hgt) Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * (1f + k * 4f), new Vector3(1.75f, 0.18f, 1.75f), A.gold);
            if (!cracked)
            {
                Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * (hgt + 1.15f), new Vector3(2.4f, 0.3f, 2.4f), A.gold);
                Flame(pos + Vector3.up * (hgt + 1.35f), 0.9f, new Color(1f, 0.72f, 0.3f));
                PointLight(pos + Vector3.up * (hgt + 2f), new Color(1f, 0.7f, 0.35f), 16f, 2f, true, 0.4f, i % 3 == 0);
            }
        }

        // the throne: stepped dais and a colossal seat carved from one block
        var th = new Vector3(0, 0, 35f);
        for (int k = 0; k < 5; k++)
            Solid(PrimitiveType.Cube, root, th + new Vector3(0, k * 0.8f + 0.4f, -k * 1.2f + 2.4f), new Vector3(20f - k * 2.6f, 0.8f, 9f - k * 1.2f), A.obsidian);
        Solid(PrimitiveType.Cube, root, th + new Vector3(0, 6f, 2.5f), new Vector3(8f, 4f, 5f), A.stone);       // seat
        Solid(PrimitiveType.Cube, root, th + new Vector3(0, 14f, 4.6f), new Vector3(8f, 18f, 1.4f), A.stone);   // back
        foreach (int s in new[] { -1, 1 })
        {
            Deco(PrimitiveType.Cube, root, th + new Vector3(s * 4.6f, 9f, 2.5f), new Vector3(1.4f, 2.2f, 5.4f), A.stone);
            Deco(PrimitiveType.Cube, root, th + new Vector3(s * 4.6f, 10.3f, 0.2f), new Vector3(1.8f, 0.5f, 1.2f), A.gold);
        }
        Deco(PrimitiveType.Cube, root, th + new Vector3(0, 23.6f, 4.6f), new Vector3(9.6f, 1.2f, 1.8f), A.gold);
        for (int k = -2; k <= 2; k++)
            WeaponMesh.Add(null, root, WeaponMesh.Rod("crownSpike", 3.5f - Mathf.Abs(k) * 0.8f, 0.45f, 0.02f, 6), A.gold, th + new Vector3(k * 1.9f, 24.2f, 4.6f), new Vector3(-90, 0, 0), false, "CrownSpike");
        PointLight(th + new Vector3(0, 12f, -5f), new Color(1f, 0.72f, 0.35f), 26f, 2.2f, true, 0.3f);

        // the cavern: walls of rock rising out of the gold, chains hanging from the dark
        for (int i = 0; i < 30; i++)
        {
            float a = i / 30f * Mathf.PI * 2f + R(-0.08f, 0.08f);
            float r = R(62f, 78f), hgt = R(50f, 90f);
            var w = Deco(PrimitiveType.Cube, root, Polar(a, r, hgt * 0.5f - 12f), new Vector3(R(16, 26), hgt, R(14, 22)), A.obsidian, new Vector3(R(-6, 6), R(0, 360), R(-6, 6)));
            w.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        for (int i = 0; i < 8; i++)
        {
            float a = R(0, Mathf.PI * 2f), r = R(32f, 50f);
            Deco(PrimitiveType.Cube, root, Polar(a, r, 60f), new Vector3(R(30, 50), 6f, R(30, 50)), A.obsidian, new Vector3(R(-10, 10), R(0, 360), R(-10, 10)));
        }
        for (int i = 0; i < 14; i++)
        {
            float a = R(0, Mathf.PI * 2f), r = R(30f, 46f), len = R(18f, 40f);
            Deco(PrimitiveType.Cylinder, root, Polar(a, r, 60f - len * 0.5f), new Vector3(0.25f, len * 0.5f, 0.25f), A.iron);
        }
        // broken rock islands drifting in the glow
        for (int i = 0; i < 16; i++)
        {
            float a = R(0, Mathf.PI * 2f), r = R(34f, 55f);
            float s = R(2.5f, 6f);
            var rock = Deco(PrimitiveType.Cube, root, Polar(a, r, R(-6f, 10f)), new Vector3(s, s * 0.6f, s * 0.9f), A.obsidian, new Vector3(R(0, 360), R(0, 360), R(0, 360)));
            var f = rock.gameObject.AddComponent<Floater>(); f.amp = R(0.3f, 1.2f); f.speed = R(0.15f, 0.4f); f.spin = R(-4f, 4f);
        }
        // the gold sea's light from below
        for (int i = 0; i < 6; i++) PointLight(Polar(i / 6f * Mathf.PI * 2f, 36f, -6f), new Color(1f, 0.6f, 0.2f), 30f, 2.4f, true, 0.25f);

        Weather(new Color(1f, 0.72f, 0.3f, 1f), 90f, 0.15f, new Vector3(0.2f, 1.1f, 0.2f), false, 9f, GameAssets.I.ember); // rising gold embers
        root.Find("Weather").position = new Vector3(0, -2f, 0);
    }

    // Slow rolling smoke column (alpha-blended soft sprites).
    static void Smoke(Vector3 pos, float size)
    {
        var A = GameAssets.I;
        if (A.mist == null) return;
        var go = new GameObject("Smoke");
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * size, 0.9f * size);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 1.2f, size * 2.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.16f, 0.14f, 0.13f, 0.5f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        var em = ps.emission; em.rateOverTime = 6f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = size * 0.3f; sh.rotation = new Vector3(-90f, 0f, 0f);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = A.mist;
        r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
    }

    // ------------------------------------------------------------------ Realm 2: Frostveil Hollow
    static void Frostveil()
    {
        var A = GameAssets.I;
        Atmosphere(new Color(0.34f, 0.4f, 0.55f), new Color(0.22f, 0.27f, 0.36f), new Color(0.12f, 0.13f, 0.17f),
            new Color(0.42f, 0.5f, 0.62f), 0.022f, new Color(0.7f, 0.8f, 1f), 0.75f, new Vector3(32f, 140f, 0f));

        Ground(A.snow);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.01f, 0), new Vector3(20, 0.005f, 20), A.ice);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.016f, 0), new Vector3(2.5f, 0.005f, 2.5f), A.crystal);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.02f, 0), new Vector3(2.1f, 0.005f, 2.1f), A.ice);
        // cracks in the frozen lake
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f + R(-0.2f, 0.2f);
            var t = Deco(PrimitiveType.Cube, root, Polar(a, R(3f, 6f), 0.02f), new Vector3(0.06f, 0.01f, R(2.5f, 5f)), A.crystal);
            t.rotation = Quaternion.LookRotation(Polar(a + R(-0.4f, 0.4f), 1f));
        }
        // snow drifts around the lake
        for (int i = 0; i < 18; i++)
        {
            float a = i / 18f * Mathf.PI * 2f;
            Deco(PrimitiveType.Sphere, root, Polar(a, R(11f, 13f), -0.2f), new Vector3(R(3, 6), R(0.6f, 1.1f), R(2, 4)), A.snow, new Vector3(0, R(0, 360), 0));
        }

        // Standing stones with glowing crystal caps
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f + 0.15f;
            var pos = Polar(a, 24f);
            bool toppled = i % 5 == 2;
            if (toppled)
            {
                Solid(PrimitiveType.Cube, root, pos + Vector3.up * 0.7f, new Vector3(1.6f, 1.4f, 5f), A.frostStone, new Vector3(R(-5, 5), a * Mathf.Rad2Deg + R(-30, 30), R(-8, 8)));
                continue;
            }
            float h = R(5f, 8f);
            Solid(PrimitiveType.Cube, root, pos + Vector3.up * h * 0.5f, new Vector3(1.7f, h, 1.2f), A.frostStone, new Vector3(R(-4, 4), -a * Mathf.Rad2Deg + 90f, R(-4, 4)));
            Deco(PrimitiveType.Cube, root, pos + Vector3.up * (h + 0.1f), new Vector3(1.9f, 0.35f, 1.4f), A.snow, new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0));
            Deco(PrimitiveType.Cube, root, pos + Vector3.up * (h + 0.8f), new Vector3(0.5f, 1.2f, 0.5f), A.crystal, new Vector3(0, 45, 12)).gameObject.AddComponent<Floater>().amp = 0.15f;
        }

        // Ice crystal clusters
        for (int c = 0; c < 9; c++)
        {
            float a = c / 9f * Mathf.PI * 2f + 0.4f;
            var center = Polar(a, R(18f, 21f));
            int n = rnd.Next(3, 6);
            for (int i = 0; i < n; i++)
            {
                float h = R(1.2f, 3.5f) * (i == 0 ? 1.4f : 1f);
                var off = new Vector3(R(-1.2f, 1.2f), 0, R(-1.2f, 1.2f));
                var t = (i == 0 ? Solid(PrimitiveType.Cube, root, center + off + Vector3.up * h * 0.35f, new Vector3(0.6f, h, 0.6f), A.crystal)
                                : Deco(PrimitiveType.Cube, root, center + off + Vector3.up * h * 0.35f, new Vector3(0.45f, h, 0.45f), A.crystal));
                t.rotation = Quaternion.Euler(R(-25, 25), R(0, 360), R(-25, 25));
            }
            if (c % 3 == 0) PointLight(center + Vector3.up * 2f, new Color(0.4f, 0.8f, 1f), 9f, 1.8f, true, 0.3f);
        }

        // Frozen cliffs as boundary
        for (int i = 0; i < 22; i++)
        {
            float a = (i + 0.5f) / 22 * Mathf.PI * 2f;
            var pos = Polar(a, 32f);
            float hgt = 7f + Mathf.PerlinNoise(i * 0.6f, 2.3f) * 8f;
            var w = Solid(PrimitiveType.Cube, root, pos + Vector3.up * hgt * 0.5f, new Vector3(10f, hgt, 3.5f), A.frostStone);
            w.rotation = Quaternion.LookRotation(-pos.normalized) * Quaternion.Euler(R(-4, 4), 0, R(-3, 3));
            Deco(PrimitiveType.Cube, root, pos + Vector3.up * (hgt + 0.2f), new Vector3(10.4f, 0.6f, 3.9f), A.snow).rotation = w.rotation;
            // icicles
            for (int k = 0; k < 3; k++)
                Deco(PrimitiveType.Cube, root, pos - pos.normalized * 1.8f + w.right * R(-4, 4) + Vector3.up * (hgt - 0.8f), new Vector3(0.18f, R(0.8f, 1.8f), 0.18f), A.ice, new Vector3(0, 45, 0));
        }

        // Pine forest beyond the cliffs
        for (int i = 0; i < 70; i++)
        {
            float a = R(0, Mathf.PI * 2f), r = R(36f, 75f);
            var pos = Polar(a, r);
            float s = R(0.8f, 1.6f);
            Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * 1.5f * s, new Vector3(0.5f, 1.5f, 0.5f) * s, A.bark);
            for (int k = 0; k < 3; k++)
            {
                float y = (2.2f + k * 1.6f) * s, w = (3.4f - k * 0.9f) * s;
                Deco(PrimitiveType.Cube, root, pos + Vector3.up * y, new Vector3(w, 1.6f * s, w), A.pineLeaf, new Vector3(0, 45 + k * 20, 0));
                Deco(PrimitiveType.Cube, root, pos + Vector3.up * (y + 0.75f * s), new Vector3(w * 0.75f, 0.25f * s, w * 0.75f), A.snow, new Vector3(0, 45 + k * 20, 0));
            }
        }

        // Monument: the Weeping Spire, a colossal glowing ice monolith
        var spire = new Vector3(0, 0, 40);
        Deco(PrimitiveType.Cube, root, spire + Vector3.up * 13f, new Vector3(4f, 26f, 4f), A.crystal, new Vector3(4, 45, 3));
        Deco(PrimitiveType.Cube, root, spire + new Vector3(-4, 7, 1), new Vector3(2.4f, 14f, 2.4f), A.crystal, new Vector3(0, 30, 16));
        Deco(PrimitiveType.Cube, root, spire + new Vector3(4, 6, -1), new Vector3(2.2f, 12f, 2.2f), A.crystal, new Vector3(0, 60, -14));
        PointLight(spire + Vector3.up * 8f - Vector3.forward * 6f, new Color(0.4f, 0.75f, 1f), 30f, 3f, true, 0.4f);

        Weather(new Color(1f, 1f, 1f, 0.85f), 450f, 0.09f, new Vector3(1.2f, -2.2f, 0.4f), false, 9f);
    }

    // ------------------------------------------------------------------ Realm 3: Stormspire Summit
    static void Stormspire()
    {
        var A = GameAssets.I;
        Atmosphere(new Color(0.28f, 0.26f, 0.45f), new Color(0.18f, 0.16f, 0.3f), new Color(0.05f, 0.04f, 0.08f),
            new Color(0.13f, 0.11f, 0.2f), 0.013f, new Color(0.65f, 0.7f, 1f), 0.9f, new Vector3(50f, 60f, 0f));

        Ground(A.stormStone, false);
        // the summit platform
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, -6f, 0), new Vector3(58, 6f, 58), A.obsidian);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, -16f, 0), new Vector3(48, 6f, 48), A.obsidian);
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.005f, 0), new Vector3(52, 0.01f, 52), A.stormStone);
        foreach (var r in new[] { 7f, 14f, 22f })
        {
            int n = Mathf.RoundToInt(r * 3f);
            for (int i = 0; i < n; i++)
            {
                if (i % 4 == 3) continue;
                float a = i / (float)n * Mathf.PI * 2f;
                var t = Deco(PrimitiveType.Cube, root, Polar(a, r, 0.02f), new Vector3(0.2f, 0.02f, 2f * Mathf.PI * r / n * 0.85f), A.stormRune);
                t.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
            }
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            var t = Deco(PrimitiveType.Cube, root, Polar(a, 14.5f, 0.021f), new Vector3(0.2f, 0.02f, 15f), A.stormRune);
            t.rotation = Quaternion.LookRotation(Polar(a, 1f));
        }
        Deco(PrimitiveType.Cylinder, root, new Vector3(0, 0.03f, 0), new Vector3(3.5f, 0.01f, 3.5f), A.stormRune);

        // broken crenellations at the edge
        for (int i = 0; i < 36; i++)
        {
            if (i % 6 == 0) continue;
            float a = i / 36f * Mathf.PI * 2f;
            float h = R(0.8f, 2.2f);
            var b = Solid(PrimitiveType.Cube, root, Polar(a, 28.3f, h * 0.5f), new Vector3(3.2f, h, 1.2f), A.obsidian);
            b.rotation = Quaternion.LookRotation(Polar(a, 1f)) * Quaternion.Euler(0, 90, R(-4, 4));
        }

        // lightning rods
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f + Mathf.PI / 6f;
            var pos = Polar(a, 23f);
            Solid(PrimitiveType.Cube, root, pos + Vector3.up * 0.6f, new Vector3(2.2f, 1.2f, 2.2f), A.obsidian, new Vector3(0, 45, 0));
            Solid(PrimitiveType.Cylinder, root, pos + Vector3.up * 5.5f, new Vector3(0.45f, 5f, 0.45f), A.iron);
            for (int k = 0; k < 3; k++)
                Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * (3f + k * 2.5f), new Vector3(1.1f - k * 0.2f, 0.12f, 1.1f - k * 0.2f), A.stormRune);
            var tip = WeaponMesh.Add(null, root, WeaponMesh.Rod("arenaRodTip", 1.2f, 0.18f, 0.006f, 6), A.iron, pos + Vector3.up * 10.6f, new Vector3(-90, 0, 0), false, "RodTip");
            Flame(pos + Vector3.up * 11.8f, 0.45f, new Color(0.62f, 0.5f, 1f));
            tip.gameObject.AddComponent<Floater>().spin = 90f;
            PointLight(pos + Vector3.up * 10.5f, new Color(0.6f, 0.5f, 1f), 14f, 2.4f, true, 0.9f, i % 2 == 0);
        }

        // floating rocks
        for (int i = 0; i < 26; i++)
        {
            float a = R(0, Mathf.PI * 2f), r = R(34f, 70f);
            var p = Polar(a, r, R(-6f, 22f));
            float s = R(2f, 7f);
            var rock = Deco(PrimitiveType.Cube, root, p, new Vector3(s, s * 0.7f, s * 0.9f), A.obsidian, new Vector3(R(0, 360), R(0, 360), R(0, 360)));
            var f = rock.gameObject.AddComponent<Floater>(); f.amp = R(0.4f, 1.6f); f.speed = R(0.2f, 0.6f); f.spin = R(-6f, 6f);
        }

        // distant peaks rising out of the clouds
        for (int i = 0; i < 18; i++)
        {
            float a = i / 18f * Mathf.PI * 2f + R(-0.1f, 0.1f);
            float r = R(80f, 120f), hgt = R(40f, 90f);
            Deco(PrimitiveType.Cube, root, Polar(a, r, -40f + hgt * 0.5f), new Vector3(R(18, 30), hgt, R(18, 30)), A.obsidian, new Vector3(R(-8, 8), R(0, 360), R(-8, 8)));
        }
        // cloud sea below
        for (int i = 0; i < 30; i++)
        {
            float a = R(0, Mathf.PI * 2f), r = R(30f, 110f);
            Deco(PrimitiveType.Sphere, root, Polar(a, r, R(-22f, -14f)), new Vector3(R(20, 40), R(4, 8), R(20, 40)), A.cloud);
        }

        // Monument: the Sky-Wound, a floating broken ring of storm-stone
        var ring = new GameObject("SkyWound").transform; ring.SetParent(root, false);
        ring.position = new Vector3(0, 18f, 42f);
        for (int i = 0; i < 20; i++)
        {
            if (i == 4 || i == 13) continue;
            float a = i / 20f * Mathf.PI * 2f;
            var t = Deco(PrimitiveType.Cube, ring, ring.position + new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, 0), new Vector3(3.2f, 1.4f, 1.6f), i % 2 == 0 ? A.obsidian : A.stormRune);
            t.rotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
        }
        Deco(PrimitiveType.Sphere, ring, ring.position, Vector3.one * 4f, A.lightning);
        var rf = ring.gameObject.AddComponent<Floater>(); rf.amp = 1.2f; rf.speed = 0.3f; rf.spin = 4f;
        PointLight(ring.position + Vector3.back * 6f, new Color(0.6f, 0.7f, 1f), 40f, 3.5f, true, 1.2f);

        Weather(new Color(0.7f, 0.75f, 1f, 0.55f), 700f, 0.05f, new Vector3(-3f, -26f, 1f), true, 1.6f);
        root.Find("Weather").position = new Vector3(0, 30f, 0);
        root.gameObject.AddComponent<StormAmbience>();
    }
}

// Re-renders the realtime reflection probe once the realm has been built (and once more after lights settle).
public class ProbeRefresher : MonoBehaviour
{
    System.Collections.IEnumerator Start()
    {
        var p = GetComponent<ReflectionProbe>();
        yield return null;
        p.RenderProbe();
        yield return new WaitForSeconds(1f);
        p.RenderProbe();
    }
}

// Quad that stays aligned with an axis (a light shaft) but turns around it to face the camera.
public class AxisBillboard : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    void LateUpdate()
    {
        var cam = Camera.main; if (cam == null) return;
        var ax = axis.normalized;
        var toCam = Vector3.ProjectOnPlane(cam.transform.position - transform.position, ax);
        if (toCam.sqrMagnitude < 1e-4f) return;
        transform.rotation = Quaternion.LookRotation(-toCam.normalized, ax);
    }
}
