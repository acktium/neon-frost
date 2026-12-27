using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// NEON FROST Unity. Komplette Szene aus Code: grosse prozedurale 3D-Cyberpunk-Stadt
/// ohne Quadrat-Raster, mehrschichtige Skyline bis zum Horizont, nasse Reflexionen,
/// Welt-Wetter, dynamische Kamera Draufsicht bis Fernsicht, echter Netzläufer,
/// wenige starke Gegner. Steuerung: WASD Lemar, Pfeile/Gamepad Lian, Maus zielen,
/// Linksklick schießen, Mausrad/Q/E Items, mittlere Maustaste halten+ziehen Kamera
/// schwenken/kippen, Alt+Mausrad Kamera-Neigung, rechte Maustaste halten schwenken,
/// Tab/F Scan, 1-4 Quickhacks, Shift Dash, Esc Pause/Menue.
/// </summary>
public partial class NeonFrostBootstrap : MonoBehaviour
{
    public static NeonFrostBootstrap Instance;
    public int stadtGroesse = 14;
    public float blockAbstand = 9f;
    public int seed = 27122026;
    public float tempo = 10f;
    public float dashTempo = 24f;

    const float WeltRadius = 150f;
    Transform lemar, lian, kameraZiel;
    Camera cam;
    Text hudText, bannerText, hackText, itemText, missionText;
    GameObject traitPanel; Text traitInfo;
    GameObject titelPanel, grafikPanel, steuerPanel, pausePanel, scanPanel;
    bool gestartet, pausiert, scanAktiv, autoTest;
    bool schulterModus; float schulterYaw, schulterPitch = 10f;
    Text fadenkreuz;
    string screenshotPfad = "";
    float testTimer;
    float hitze, bannerTimer, schussCooldown, ram = 10f, ramMax = 10f, trace;
    int credits = 120, ebene = 1, itemIndex, xp, spielerStufe = 1;
    float rufPolizei, rufGang, rufZivil = 10f;
    float traceFaktor = 1f, hitzeFaktor = 1f, schadenFaktor = 1f, tempoFaktor = 1f;
    float hitstopTimer, kameraKick, schussBuffer, dashBuffer, dashCooldown, ablenkCooldown;
    Vector3 ablenkPunkt; float ablenkTimer;
    bool traitOffen;
    float lemarHp = 120f, lianHp = 120f, vertrauen = 55f;
    float kameraYaw, kameraPitch = 62f, kameraDistanz = 28f, kameraSens = 1f;
    bool kameraInvert;
    KeyCode kameraTaste = KeyCode.Mouse2;
    bool warteAufTaste;
    System.Random rng;
    ParticleSystem wetter;
    PostProcessVolume postVolume;
    Bloom bloom;
    readonly string[] items = { "Pulsgewehr", "Frostgranate", "Medkit", "EMP-Ladung" };
    readonly float[] hackKosten = { 2f, 3f, 4f, 6f };
    readonly string[] hackNamen = { "Kurzschluss", "Überhitzung", "Waffenstörung", "Systemreset" };
    readonly float[] hackCooldown = new float[4];

    class Gegner
    {
        public Transform t; public string art; public float hp, maxHp, tempo, schaden;
        public Vector3 ziel; public float zustandTimer, angriffTimer, telegraph, upload, uploadDauer;
        public int hackIndex = -1; public float stun, dot, dotTimer, waffenStoerung;
        public Renderer rend; public Material mat; public Color basisFarbe;
        public Transform hpBalken; public bool elite;
    }
    class HackZiel
    {
        public Transform t; public string name; public Gegner gegner; public float hp = 60f;
        public bool kameraObjekt; public Renderer rend;
    }
    class Mission { public string typ, titel, wege; public Gegner zielGegner;
        public Transform zielObjekt; public bool erledigt; public int belohnung; }
    class Npc { public Transform t; public string fraktion; public float hp = 120f;
        public Vector3 ziel; public float timer, angriffTimer; public Renderer rend; }
    class Umwelt { public Transform t; public string art; public float hp = 50f; public bool aktiv = true; }
    class SchadensZahl { public Transform t; public float timer; }
    readonly List<Mission> missionen = new List<Mission>();
    readonly List<Npc> npcs = new List<Npc>();
    readonly List<Umwelt> umwelt = new List<Umwelt>();
    readonly List<SchadensZahl> schadensZahlen = new List<SchadensZahl>();
    readonly List<Gegner> gegner = new List<Gegner>();
    readonly List<HackZiel> hackZiele = new List<HackZiel>();
    HackZiel gewaehltesZiel;
    readonly List<Renderer> gebaeude = new List<Renderer>();
    readonly List<Bounds> kollisionsBoxen = new List<Bounds>();
    readonly HashSet<Renderer> gebaeudeSet = new HashSet<Renderer>();
    float fadeTimer; int laternenZaehler;
    readonly HashSet<Renderer> ausgeblendet = new HashSet<Renderer>();
    readonly List<Transform> projektile = new List<Transform>();
    readonly List<Vector3> projektilRichtung = new List<Vector3>();
    readonly List<bool> projektilFeind = new List<bool>();
    readonly List<Vector3> deckungen = new List<Vector3>();
    Texture2D fensterTex, weichTex, verlaufTex, asphaltTex;
    AudioSource musikA, musikB, sfxQuelle;
    AudioClip clipMenu, clipSpiel, clipBoss, clipKampf;
    AudioClip sfxSchuss, sfxTreffer, sfxDash, sfxHack, sfxKlick, sfxHover, sfxExplosion, sfxMission;
    float musikLaut = 0.8f, sfxLaut = 0.9f, musikFade;
    bool musikAktivA = true; string musikZiel = "";
    float funkTimer = 18f, direktorTimer = 45f;
    int polizeiSterne;
    Material bodenMat, fassadenMat, dunkelMat, metallMat;

    float Zufall(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    Color Neon(int i)
    {
        Color[] n = { new Color(0.1f,0.9f,1f), new Color(1f,0.25f,0.75f),
            new Color(0.5f,0.35f,1f), new Color(1f,0.55f,0.15f), new Color(0.2f,1f,0.65f) };
        return n[Mathf.Abs(i) % n.Length];
    }
    static Material Mat(Color c, float emission = 0f, float gloss = 0.65f, float metall = 0.25f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c; m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metall);
        if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); }
        return m;
    }
    Material TransparentMat(Color c, Texture tex = null)
    {
        var m = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
        m.color = c; if (tex != null) m.mainTexture = tex;
        m.renderQueue = 3000; return m;
    }

    void Awake()
    {
        // 2D-Port des Originals ist jetzt der Hauptweg (Lian 27.12.2026)
        gameObject.AddComponent<NeonFrost2D>(); enabled=false; return;
        Instance = this;
        rng = new System.Random(seed + ebene * 7919);
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-neonAutoStart") autoTest = true;
            if (args[i] == "-neonScreenshot" && i + 1 < args.Length) screenshotPfad = args[i + 1];
            if (args[i] == "-neonYaw" && i + 1 < args.Length)
                float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out kameraYaw);
            if (args[i] == "-neonSchulter") schulterModus = true;
            if (args[i] == "-neonPitch" && i + 1 < args.Length)
                float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out kameraPitch);
        }
        kameraSens = PlayerPrefs.GetFloat("KameraSens", 1f);
        kameraInvert = PlayerPrefs.GetInt("KameraInvert", 0) == 1;
        ErzeugeTexturen();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.02f, 0.04f, 0.10f);
        RenderSettings.fogDensity = 0.0016f;
        RenderSettings.ambientLight = new Color(0.30f, 0.36f, 0.52f);
        RenderSettings.reflectionIntensity = 1.25f;
        BaueHimmelUndLicht();
        BaueLevel1();
        BaueSkyline();
        BaueHorizontStadt();
        lemar = BaueBruder("Lemar", new Vector3(-1.4f, 1f, -8f), 1.0f,
            new Color(0.55f, 0.38f, 0.26f), new Color(0.1f, 0.9f, 1f));
        lian = BaueBruder("Lian", new Vector3(1.4f, 0.85f, -8f), 0.85f,
            new Color(0.85f, 0.72f, 0.60f), new Color(1f, 0.25f, 0.75f));
        BaueGegnerRunde();
        BaueFraktionenUndUmwelt();
        ErzeugeMissionen();
        BaueKamera();
        BaueWetter();
        BaueUi();
        BaueAudio();
        // Level 1 handdesignt, keine Zufalls-Geschäftszeile mehr.
        Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
        ZeigeBanner("EBENE 1 — NEUSTADT IM FROST");
        if (autoTest) { QualitySettings.SetQualityLevel(0, true);
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.pixelLightCount = 2; QualitySettings.antiAliasing = 0;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30;
            if (postVolume != null) postVolume.enabled = false;
            var ppLayer = cam.GetComponent<PostProcessLayer>();
            if (ppLayer != null) ppLayer.enabled = false;
            if (wetter != null) wetter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); gestartet = true; titelPanel.SetActive(false); kameraPitch = 34f; }
    }

    void ErzeugeTexturen()
    {
        fensterTex = new Texture2D(512, 512);
        for (int y = 0; y < 512; y++) for (int x = 0; x < 512; x++)
        {
            int fx = x / 42, fy = y / 36;
            var r = new System.Random(fx * 131 + fy * 17 + 5);
            double typ = r.NextDouble();
            bool fenster = (x % 42) > 7 && (x % 42) < 35 && (y % 36) > 7 && (y % 36) < 29;
            bool balkon = (y % 36) >= 29 && (y % 36) < 32 && typ > 0.72;
            bool klima = (x % 42) > 30 && (x % 42) < 39 && (y % 36) > 24 && (y % 36) < 33 && typ > 0.82;
            Color c = new Color(0.075f + (fy % 3) * 0.012f, 0.09f, 0.14f);
            if (fenster && typ < 0.38) c = typ < 0.10
                ? new Color(0.35f, 0.88f, 1f) : new Color(1f, 0.74f, 0.42f);
            else if (fenster && typ < 0.52) c = new Color(0.16f, 0.30f, 0.42f);
            else if (fenster) c = new Color(0.05f, 0.08f, 0.13f);
            if (fenster && ((x % 42) == 21 || (y % 36) == 18)) c *= 0.45f;
            if (balkon) c = new Color(0.22f, 0.26f, 0.34f);
            if (klima) c = new Color(0.42f, 0.46f, 0.52f);
            fensterTex.SetPixel(x, y, c);
        }
        asphaltTex = new Texture2D(256, 256);
        var ar = new System.Random(42);
        for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
        {
            float n = (float)ar.NextDouble() * 0.05f;
            Color c = new Color(0.055f + n, 0.065f + n, 0.095f + n);
            if ((x % 64) < 3 || (y % 64) < 3) c *= 0.72f;
            if (ar.NextDouble() < 0.012) c = new Color(0.30f, 0.38f, 0.50f);
            asphaltTex.SetPixel(x, y, c);
        }
        asphaltTex.Apply(); asphaltTex.wrapMode = TextureWrapMode.Repeat;
        fensterTex.Apply(); fensterTex.wrapMode = TextureWrapMode.Repeat; fensterTex.filterMode = FilterMode.Point; asphaltTex.filterMode = FilterMode.Point;
        weichTex = new Texture2D(128, 128);
        verlaufTex = new Texture2D(64, 128);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64)) / 64f;
            float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
            weichTex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++)
        {
            float a = Mathf.Pow(1f - y / 127f, 2.2f) * Mathf.Sin(x / 63f * Mathf.PI);
            verlaufTex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        weichTex.Apply(); verlaufTex.Apply();
        fassadenMat = new Material(Shader.Find("Standard"));
        fassadenMat.mainTexture = fensterTex;
        fassadenMat.EnableKeyword("_EMISSION");
        fassadenMat.SetTexture("_EmissionMap", fensterTex);
        fassadenMat.SetColor("_EmissionColor", new Color(0.42f, 0.42f, 0.46f));
        fassadenMat.SetFloat("_Glossiness", 0.45f); fassadenMat.SetFloat("_Metallic", 0.35f);
        bodenMat = Mat(new Color(0.85f, 0.92f, 1.10f), 0.05f, 0.96f, 0.55f); bodenMat.mainTexture = asphaltTex; bodenMat.mainTextureScale = new Vector2(160f, 160f);
        dunkelMat = Mat(new Color(0.05f, 0.06f, 0.10f), 0f, 0.5f, 0.4f);
        metallMat = Mat(new Color(0.16f, 0.19f, 0.26f), 0f, 0.85f, 0.8f);
    }

    void BaueHimmelUndLicht()
    {
        var himmel = new Material(Shader.Find("Skybox/Procedural"));
        himmel.SetColor("_SkyTint", new Color(0.05f, 0.10f, 0.24f));
        himmel.SetColor("_GroundColor", new Color(0.02f, 0.03f, 0.06f));
        himmel.SetFloat("_Exposure", 0.65f); himmel.SetFloat("_AtmosphereThickness", 1.4f);
        RenderSettings.skybox = himmel;
        var mond = new GameObject("Mondlicht");
        var dl = mond.AddComponent<Light>();
        dl.type = LightType.Directional; dl.color = new Color(0.55f, 0.68f, 1f);
        dl.intensity = 0.85f; dl.shadows = LightShadows.Soft;
        dl.shadowStrength = 0.75f;
        mond.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        var mondScheibe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mondScheibe.transform.position = new Vector3(-260f, 210f, 420f);
        mondScheibe.transform.localScale = Vector3.one * 34f;
        Destroy(mondScheibe.GetComponent<Collider>());
        mondScheibe.GetComponent<Renderer>().material = Mat(new Color(0.92f,0.96f,1f), 1.6f, 0.1f, 0f);
        for (int i = 0; i < 26; i++)
        {
            var wolke = GameObject.CreatePrimitive(PrimitiveType.Quad);
            float ww = Zufall(0, Mathf.PI*2f), wr = Zufall(220f, 620f);
            wolke.transform.position = new Vector3(Mathf.Cos(ww)*wr, Zufall(120f,210f), Mathf.Sin(ww)*wr);
            wolke.transform.LookAt(Vector3.zero + Vector3.up*40f);
            wolke.transform.localScale = new Vector3(Zufall(120f,260f), Zufall(18f,42f), 1f);
            Destroy(wolke.GetComponent<Collider>());
            wolke.GetComponent<Renderer>().material = TransparentMat(new Color(0.45f,0.55f,0.80f,0.16f), weichTex);
        }
        var probeGo = new GameObject("ReflexionsProbe");
        probeGo.transform.position = new Vector3(0, 12f, 0);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
        probe.size = new Vector3(320f, 80f, 320f); probe.resolution = 128;
        probe.RenderProbe();
    }

    // Extrudiertes Polygon-Gebäude: unregelmaessiger Grundriss, Dach, UV nach Metern.
    GameObject BaueGebäude(Vector3 pos, float breite, float tiefe, float hoehe,
        float drehung, Material mat, bool kollision = true)
    {
        int ecken = rng.Next(4, 8);
        var punkte = new Vector2[ecken];
        for (int i = 0; i < ecken; i++)
        {
            float w = i / (float)ecken * Mathf.PI * 2f;
            float r = Zufall(0.72f, 1.05f);
            punkte[i] = new Vector2(Mathf.Cos(w) * breite * 0.5f * r,
                                    Mathf.Sin(w) * tiefe * 0.5f * r);
        }
        var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
        float umfang = 0f;
        for (int i = 0; i < ecken; i++)
        {
            var a = punkte[i]; var b = punkte[(i + 1) % ecken];
            float len = Vector2.Distance(a, b);
            int s = verts.Count;
            verts.Add(new Vector3(a.x, 0, a.y)); verts.Add(new Vector3(b.x, 0, b.y));
            verts.Add(new Vector3(b.x, hoehe, b.y)); verts.Add(new Vector3(a.x, hoehe, a.y));
            uvs.Add(new Vector2(umfang / 24f, 0)); uvs.Add(new Vector2((umfang + len) / 24f, 0));
            uvs.Add(new Vector2((umfang + len) / 24f, hoehe / 24f)); uvs.Add(new Vector2(umfang / 24f, hoehe / 24f));
            tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            umfang += len;
        }
        int dach = verts.Count;
        verts.Add(new Vector3(0, hoehe, 0)); uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < ecken; i++)
        {
            verts.Add(new Vector3(punkte[i].x, hoehe, punkte[i].y));
            uvs.Add(new Vector2(punkte[i].x / 7f, punkte[i].y / 7f));
        }
        for (int i = 0; i < ecken; i++)
            tris.AddRange(new[] { dach, dach + 1 + (i + 1) % ecken, dach + 1 + i });
        var mesh = new Mesh();
        mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.SetUVs(0, uvs);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("Gebäude");
        go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, drehung, 0);
        go.AddComponent<MeshFilter>().mesh = mesh;
        var rend = go.AddComponent<MeshRenderer>(); rend.material = mat;
        if (kollision) { go.AddComponent<MeshCollider>().sharedMesh = mesh; kollisionsBoxen.Add(rend.bounds); }
        gebaeude.Add(rend); gebaeudeSet.Add(rend);
        return go;
    }

    void NeonSchild(Vector3 pos, float drehung, Color farbe, float breite = 5f)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
        s.transform.position = pos; s.transform.rotation = Quaternion.Euler(0, drehung, 0);
        s.transform.localScale = new Vector3(breite, 0.9f, 0.12f);
        Destroy(s.GetComponent<Collider>());
        s.GetComponent<Renderer>().material = Mat(farbe, 3.2f, 0.3f, 0f);
        string[] woerter = { "NEON", "FROST", "BAR", "RAMEN", "HOTEL", "24H", "CLUB", "MARKT", "WERK", "CAFE" };
        var schrift = new GameObject("NeonSchrift");
        schrift.transform.position = pos + Quaternion.Euler(0,drehung,0) * new Vector3(0,0,0.22f);
        schrift.transform.rotation = Quaternion.Euler(0,drehung,0);
        var tm = schrift.AddComponent<TextMesh>();
        tm.text = woerter[Mathf.Abs((int)(pos.x*3+pos.z)) % woerter.Length];
        tm.fontSize = 96; tm.characterSize = 0.09f; tm.anchor = TextAnchor.MiddleCenter;
        tm.color = Color.white; tm.fontStyle = FontStyle.Bold;
        // Weiche nasse Reflexion: Verlauf-Quad flach auf dem Boden, kein harter Strich.
        var refl = GameObject.CreatePrimitive(PrimitiveType.Quad);
        refl.transform.position = new Vector3(pos.x, 0.06f, pos.z);
        refl.transform.rotation = Quaternion.Euler(90f, drehung, 0);
        refl.transform.localScale = new Vector3(breite * 1.5f, 9f, 1f);
        Destroy(refl.GetComponent<Collider>());
        var c = farbe; c.a = 0.34f;
        refl.GetComponent<Renderer>().material = TransparentMat(c, verlaufTex);
    }

    void Laterne(Vector3 pos, Color farbe)
    {
        var mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mast.transform.position = pos + Vector3.up * 3.2f;
        mast.transform.localScale = new Vector3(0.16f, 3.2f, 0.16f);
        mast.GetComponent<Renderer>().material = metallMat;
        var kopf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        kopf.transform.position = pos + Vector3.up * 6.5f;
        kopf.transform.localScale = Vector3.one * 0.55f;
        Destroy(kopf.GetComponent<Collider>());
        kopf.GetComponent<Renderer>().material = Mat(farbe, 3.5f, 0.2f, 0f);
        laternenZaehler++;
        if (laternenZaehler % 3 == 0)
        {
        var lichtGo = new GameObject("LaternenSpot");
        lichtGo.transform.position = pos + Vector3.up * 6.4f;
        lichtGo.transform.rotation = Quaternion.Euler(90f, 0, 0);
        var spot = lichtGo.AddComponent<Light>();
        spot.type = LightType.Spot; spot.color = farbe; spot.intensity = 2.4f;
        spot.range = 24f; spot.spotAngle = 72f; spot.shadows = LightShadows.None;
        }
        // Volumetrischer Kegel: weicher Alpha-Verlauf statt Lichtstrich.
        var kegel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        kegel.transform.position = pos + Vector3.up * 3.2f;
        kegel.transform.localScale = new Vector3(7.5f, 3.2f, 7.5f);
        Destroy(kegel.GetComponent<Collider>());
        var kc = farbe; kc.a = 0.055f;
        var km = TransparentMat(kc, verlaufTex); km.SetFloat("_ZWrite", 0f);
        kegel.GetComponent<Renderer>().material = km;
        // Weicher Lichtpool auf nassem Boden.
        var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pool.transform.position = pos + Vector3.up * 0.05f;
        pool.transform.rotation = Quaternion.Euler(90f, 0, 0);
        pool.transform.localScale = new Vector3(17f, 17f, 1f);
        Destroy(pool.GetComponent<Collider>());
        var pc = farbe; pc.a = 0.30f;
        pool.GetComponent<Renderer>().material = TransparentMat(pc, weichTex);
    }

    void BaueAuto(Vector3 pos, float drehung, Color farbe)
    {
        var wurzel = new GameObject("Auto");
        wurzel.transform.position = pos; wurzel.transform.rotation = Quaternion.Euler(0, drehung, 0);
        var karosserie = GameObject.CreatePrimitive(PrimitiveType.Cube);
        karosserie.transform.SetParent(wurzel.transform, false);
        karosserie.transform.localPosition = new Vector3(0, 0.55f, 0);
        karosserie.transform.localScale = new Vector3(1.9f, 0.75f, 4.8f);
        karosserie.GetComponent<Renderer>().material = Mat(farbe, 0f, 0.95f, 0.7f);
        var kabine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        kabine.transform.SetParent(wurzel.transform, false);
        kabine.transform.localPosition = new Vector3(0, 1.15f, -0.2f);
        kabine.transform.localScale = new Vector3(1.7f, 0.65f, 2.2f);
        kabine.GetComponent<Renderer>().material = Mat(new Color(0.05f, 0.10f, 0.16f), 0.15f, 0.98f, 0.6f);
        for (int i = 0; i < 4; i++)
        {
            var rad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rad.transform.SetParent(wurzel.transform, false);
            rad.transform.localPosition = new Vector3(i % 2 == 0 ? -0.95f : 0.95f, 0.38f, i < 2 ? 1.55f : -1.55f);
            rad.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            rad.transform.localScale = new Vector3(0.75f, 0.28f, 0.75f);
            rad.GetComponent<Renderer>().material = Mat(new Color(0.02f, 0.02f, 0.03f), 0f, 0.4f, 0.2f);
        }
        var licht = GameObject.CreatePrimitive(PrimitiveType.Cube);
        licht.transform.SetParent(wurzel.transform, false);
        licht.transform.localPosition = new Vector3(0, 0.62f, 2.32f);
        licht.transform.localScale = new Vector3(1.7f, 0.18f, 0.08f);
        Destroy(licht.GetComponent<Collider>());
        licht.GetComponent<Renderer>().material = Mat(new Color(0.75f, 0.95f, 1f), 3f, 0.2f, 0f);
        deckungen.Add(pos);
    }

    void BaueStadt()
    {
        var boden = GameObject.CreatePrimitive(PrimitiveType.Plane);
        boden.name = "Nasser Asphalt";
        boden.transform.localScale = new Vector3(90, 1, 90);
        boden.GetComponent<Renderer>().material = bodenMat;
        // Schneefelder mit weichem Rand (Alpha-Verlauf, keine Rechteck-Kante).
        for (int i = 0; i < 46; i++)
        {
            float w = Zufall(0, Mathf.PI * 2f), r = Zufall(14f, WeltRadius);
            var feld = GameObject.CreatePrimitive(PrimitiveType.Quad);
            feld.transform.position = new Vector3(Mathf.Cos(w) * r, 0.04f, Mathf.Sin(w) * r);
            feld.transform.rotation = Quaternion.Euler(90f, Zufall(0, 360f), 0);
            float s = Zufall(14f, 38f);
            feld.transform.localScale = new Vector3(s, s * Zufall(0.5f, 1f), 1f);
            Destroy(feld.GetComponent<Collider>());
            feld.GetComponent<Renderer>().material =
                TransparentMat(new Color(0.72f, 0.82f, 0.98f, 0.34f), weichTex);
        }
        // Straßen als geschwungene Avenuen statt Raster: Segmente folgen Bögen.
        for (int avenue = 0; avenue < 7; avenue++)
        {
            float basisWinkel = avenue / 7f * Mathf.PI * 2f + Zufall(-0.2f, 0.2f);
            Vector3 prev = Vector3.zero;
            for (int seg = 1; seg <= 16; seg++)
            {
                float r = seg * 10f;
                float w = basisWinkel + Mathf.Sin(seg * 0.55f + avenue) * 0.16f;
                var p = new Vector3(Mathf.Cos(w) * r, 0.03f, Mathf.Sin(w) * r);
                var straße = GameObject.CreatePrimitive(PrimitiveType.Cube);
                straße.transform.position = (prev + p) * 0.5f + Vector3.up * 0.02f;
                straße.transform.LookAt(p + Vector3.up * 0.02f);
                straße.transform.localScale = new Vector3(8.5f, 0.06f, Vector3.Distance(prev, p) + 2f);
                Destroy(straße.GetComponent<Collider>());
                straße.GetComponent<Renderer>().material = Mat(new Color(0.10f, 0.13f, 0.22f), 0.06f, 0.97f, 0.6f);
                if (seg % 3 == 0) Laterne(p + new Vector3(Zufall(-5f, 5f), 0, Zufall(-5f, 5f)), Neon(avenue + seg));
                if (seg % 4 == 1) BaueAuto(p + new Vector3(Zufall(-3f, 3f), 0, Zufall(-3f, 3f)),
                    Zufall(0, 360f), Neon(avenue) * 0.35f);
                prev = p;
            }
        }
        // Viertel mit eigener Dichte/Hoehe, organisch gestreut, groesser als vorher.
        string[] viertel = { "NEUSTADT", "HAFEN", "MARKT", "KLINIK", "BAHNHOF", "SCHIEFER BAUM", "ALTSTADT" };
        for (int i = 0; i < 170; i++)
        {
            float w = Zufall(0, Mathf.PI * 2f);
            float r = 36f + Mathf.Pow((float)rng.NextDouble(), 0.72f) * (WeltRadius - 34f);
            var pos = new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r);
            int v = Mathf.Abs(Mathf.FloorToInt(w / (Mathf.PI * 2f) * viertel.Length)) % viertel.Length;
            float hoehe = (v == 3 ? Zufall(8f, 20f) : v == 2 ? Zufall(4f, 10f) : Zufall(7f, 30f)) * (r < 70f ? 0.55f : 1f);
            float breite = Zufall(8f, 20f), tiefe = Zufall(8f, 20f), drehung = Zufall(0, 360f);
            var mat = new Material(fassadenMat);
            mat.color = Color.Lerp(new Color(0.75f, 0.82f, 1f), new Color(1f, 0.88f, 0.8f), (float)rng.NextDouble());
            var haus = BaueGebäude(pos, breite, tiefe, hoehe, drehung, mat);
            haus.name = viertel[v];
            // Dachaufbauten: Antenne, Klima, Neon-Kante -> mehr Polygone/Detail.
            if (rng.NextDouble() < 0.55)
            {
                var antenne = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                antenne.transform.position = pos + Vector3.up * (hoehe + Zufall(2f, 5f));
                antenne.transform.localScale = new Vector3(0.12f, Zufall(2f, 5f), 0.12f);
                Destroy(antenne.GetComponent<Collider>());
                antenne.GetComponent<Renderer>().material = metallMat;
                var blink = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blink.transform.position = antenne.transform.position + Vector3.up * antenne.transform.localScale.y;
                blink.transform.localScale = Vector3.one * 0.42f;
                Destroy(blink.GetComponent<Collider>());
                blink.GetComponent<Renderer>().material = Mat(new Color(1f, 0.15f, 0.25f), 3.5f, 0.2f, 0f);
            }
            if (rng.NextDouble() < 0.4)
                NeonSchild(pos + Vector3.up * Zufall(3f, Mathf.Max(4f, hoehe * 0.6f)),
                    drehung, Neon(i), Zufall(3.5f, 8f));
            if (i % 17 == 0)
            {
                var kameraGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                kameraGo.name = "Ueberwachungskamera";
                kameraGo.transform.position = pos + Vector3.up * Zufall(5f, 9f);
                kameraGo.transform.localScale = Vector3.one * 0.8f;
                kameraGo.GetComponent<Renderer>().material = Mat(new Color(0.9f, 0.2f, 0.25f), 1.6f, 0.4f, 0.5f);
                hackZiele.Add(new HackZiel { t = kameraGo.transform, name = "Ueberwachungskamera",
                    kameraObjekt = true, rend = kameraGo.GetComponent<Renderer>() });
            }
        }
        // Marktstaende, Container, Schiefer Baum als Landmarken/Deckung.
        for (int i = 0; i < 36; i++)
        {
            float w = Zufall(0, Mathf.PI * 2f), r = Zufall(16f, 95f);
            var pos = new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = pos + Vector3.up * 1.1f;
            box.transform.rotation = Quaternion.Euler(0, Zufall(0, 360f), 0);
            box.transform.localScale = new Vector3(Zufall(2.5f, 6f), 2.2f, Zufall(2f, 3.5f));
            box.GetComponent<Renderer>().material = Mat(Neon(i) * 0.30f, 0.12f, 0.7f, 0.5f);
            deckungen.Add(pos);
        }
        var baum = new GameObject("Schiefer Baum");
        baum.transform.position = new Vector3(38f, 0, -30f);
        var stamm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stamm.transform.SetParent(baum.transform, false);
        stamm.transform.localPosition = new Vector3(0, 5f, 0);
        stamm.transform.localRotation = Quaternion.Euler(0, 0, 14f);
        stamm.transform.localScale = new Vector3(0.9f, 5f, 0.9f);
        stamm.GetComponent<Renderer>().material = Mat(new Color(0.10f, 0.07f, 0.06f), 0f, 0.6f, 0.1f);
        for (int i = 0; i < 9; i++)
        {
            var krone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            krone.transform.SetParent(baum.transform, false);
            krone.transform.localPosition = new Vector3(Zufall(-4f, 4f), Zufall(9f, 14f), Zufall(-4f, 4f));
            krone.transform.localScale = Vector3.one * Zufall(3.5f, 6.5f);
            Destroy(krone.GetComponent<Collider>());
            krone.GetComponent<Renderer>().material = Mat(new Color(0.08f, 0.30f, 0.28f), 0.35f, 0.5f, 0.1f);
        }
    }

    void BaueSkyline()
    {
        // Drei Schichten riesiger Stadt bis zum Horizont, kein Schwarz, keine Fake-Wand.
        for (int schicht = 0; schicht < 3; schicht++)
        {
            float radius = 205f + schicht * 95f;
            int anzahl = 90 - schicht * 16;
            for (int i = 0; i < anzahl; i++)
            {
                float w = i / (float)anzahl * Mathf.PI * 2f + Zufall(-0.03f, 0.03f);
                float r = radius + Zufall(-22f, 22f);
                var pos = new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r);
                float hoehe = Zufall(38f, 95f) + schicht * 34f;
                var mat = new Material(fassadenMat);
                mat.color = Color.Lerp(new Color(0.55f, 0.65f, 0.9f),
                    new Color(0.35f, 0.42f, 0.65f), schicht / 2f);
                BaueGebäude(pos, Zufall(20f, 42f), Zufall(20f, 42f), hoehe,
                    Zufall(0, 360f), mat, false);
                if (rng.NextDouble() < 0.3)
                    NeonSchild(pos + Vector3.up * hoehe * Zufall(0.45f, 0.85f),
                        -w * Mathf.Rad2Deg, Neon(i + schicht), Zufall(8f, 18f));
            }
        }
    }


    // Echte 3D-Stadt bis zum Horizont: alle Gebäude sind extrudierte Polygone
    // mit Fenstern auf jeder Seite, keine flachen Kulissen. Aus jeder
    // Kamera-Richtung (360 Grad) steht Stadt, Straßenlichter und Landmarken.
    void BaueHorizontStadt()
    {
        // Weitere Hoehenstaffelung: ferne Ringe, dichter und hoeher.
        for (int ring = 0; ring < 3; ring++)
        {
            float radius = 470f + ring * 130f;
            int anzahl = 70 - ring * 12;
            for (int i = 0; i < anzahl; i++)
            {
                float w = i / (float)anzahl * Mathf.PI * 2f + Zufall(-0.04f, 0.04f);
                float r = radius + Zufall(-35f, 35f);
                var pos = new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r);
                float hoehe = Zufall(55f, 150f) + ring * 45f;
                var mat = new Material(fassadenMat);
                mat.color = Color.Lerp(new Color(0.42f,0.52f,0.78f),
                    new Color(0.30f,0.38f,0.60f), ring / 2f);
                BaueGebäude(pos, Zufall(26f, 55f), Zufall(26f, 55f), hoehe,
                    Zufall(0, 360f), mat, false);
                if (rng.NextDouble() < 0.35)
                    NeonSchild(pos + Vector3.up * hoehe * Zufall(0.4f, 0.85f),
                        -w * Mathf.Rad2Deg, Neon(i + ring * 3), Zufall(10f, 22f));
            }
        }
        // Straßen/Lichter bis zum Horizont: radiale Lichtketten + Ringstraßen.
        for (int avenue = 0; avenue < 12; avenue++)
        {
            float w = avenue / 12f * Mathf.PI * 2f;
            for (int seg = 0; seg < 26; seg++)
            {
                float r = 165f + seg * 24f;
                var pos = new Vector3(Mathf.Cos(w + Mathf.Sin(seg * 0.4f) * 0.03f) * r, 0.4f,
                    Mathf.Sin(w + Mathf.Sin(seg * 0.4f) * 0.03f) * r);
                var punkt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                punkt.transform.position = pos + Vector3.up * Zufall(2f, 5f);
                punkt.transform.localScale = Vector3.one * Zufall(0.9f, 1.7f);
                Destroy(punkt.GetComponent<Collider>());
                punkt.GetComponent<Renderer>().material =
                    Mat(seg % 3 == 0 ? Neon(avenue) : new Color(1f, 0.78f, 0.45f), 2.6f, 0.2f, 0f);
                // Nasse Reflexion als weicher Verlauf, kein Strich.
                var refl = GameObject.CreatePrimitive(PrimitiveType.Quad);
                refl.transform.position = new Vector3(pos.x, 0.08f, pos.z);
                refl.transform.rotation = Quaternion.Euler(90f, -w * Mathf.Rad2Deg, 0);
                refl.transform.localScale = new Vector3(3.2f, 15f, 1f);
                Destroy(refl.GetComponent<Collider>());
                var rc = Neon(avenue); rc.a = 0.20f;
                refl.GetComponent<Renderer>().material = TransparentMat(rc, verlaufTex);
            }
        }
        for (int ring = 0; ring < 3; ring++)
        {
            float radius = 250f + ring * 150f;
            for (int i = 0; i < 72; i++)
            {
                float w = i / 72f * Mathf.PI * 2f;
                var pos = new Vector3(Mathf.Cos(w) * radius, 0.5f, Mathf.Sin(w) * radius);
                var punkt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                punkt.transform.position = pos + Vector3.up * 3.5f;
                punkt.transform.localScale = Vector3.one * 1.15f;
                Destroy(punkt.GetComponent<Collider>());
                punkt.GetComponent<Renderer>().material =
                    Mat(i % 6 == 0 ? Neon(ring + i) : new Color(0.85f, 0.9f, 1f), 2.2f, 0.2f, 0f);
            }
        }
        // Landmarken in vier Himmelsrichtungen: Orientierung aus jedem Winkel.
        string[] landmarken = { "Frostturm Nord", "Hafenkran Ost", "Neonbogen Sued", "Klinikturm West" };
        for (int i = 0; i < 4; i++)
        {
            float w = i * Mathf.PI * 0.5f + 0.4f;
            var pos = new Vector3(Mathf.Cos(w) * 330f, 0, Mathf.Sin(w) * 330f);
            var mat = new Material(fassadenMat);
            mat.color = new Color(0.65f, 0.72f, 0.95f);
            var turm = BaueGebäude(pos, 34f, 34f, 185f + i * 22f, i * 24f, mat, false);
            turm.name = landmarken[i];
            var spitze = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spitze.transform.position = pos + Vector3.up * (205f + i * 22f);
            spitze.transform.localScale = new Vector3(0.7f, 22f, 0.7f);
            Destroy(spitze.GetComponent<Collider>());
            spitze.GetComponent<Renderer>().material = metallMat;
            var leuchtfeuer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leuchtfeuer.transform.position = pos + Vector3.up * (228f + i * 22f);
            leuchtfeuer.transform.localScale = Vector3.one * 4.2f;
            Destroy(leuchtfeuer.GetComponent<Collider>());
            leuchtfeuer.GetComponent<Renderer>().material = Mat(Neon(i), 4.2f, 0.2f, 0f);
            var licht = leuchtfeuer.AddComponent<Light>();
            licht.type = LightType.Point; licht.color = Neon(i);
            licht.intensity = 2.2f; licht.range = 120f;
            NeonSchild(pos + Vector3.up * 95f, -w * Mathf.Rad2Deg, Neon(i), 30f);
        }
        // Erhoehte Ring-Autobahn als echte 3D-Geometrie rundum.
        for (int i = 0; i < 64; i++)
        {
            float w1 = i / 64f * Mathf.PI * 2f, w2 = (i + 1) / 64f * Mathf.PI * 2f;
            var a = new Vector3(Mathf.Cos(w1) * 215f, 26f, Mathf.Sin(w1) * 215f);
            var b = new Vector3(Mathf.Cos(w2) * 215f, 26f, Mathf.Sin(w2) * 215f);
            var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.transform.position = (a + b) * 0.5f;
            segment.transform.LookAt(b);
            segment.transform.localScale = new Vector3(9f, 1.1f, Vector3.Distance(a, b) + 0.6f);
            Destroy(segment.GetComponent<Collider>());
            segment.GetComponent<Renderer>().material = Mat(new Color(0.05f,0.07f,0.12f), 0.15f, 0.9f, 0.6f);
            if (i % 4 == 0)
            {
                var pfeiler = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pfeiler.transform.position = new Vector3(a.x, 13f, a.z);
                pfeiler.transform.localScale = new Vector3(1.6f, 13f, 1.6f);
                Destroy(pfeiler.GetComponent<Collider>());
                pfeiler.GetComponent<Renderer>().material = metallMat;
                var kante = GameObject.CreatePrimitive(PrimitiveType.Cube);
                kante.transform.position = a + Vector3.up * 1.1f;
                kante.transform.localScale = new Vector3(9.4f, 0.35f, 0.35f);
                kante.transform.LookAt(b + Vector3.up * 1.1f);
                Destroy(kante.GetComponent<Collider>());
                kante.GetComponent<Renderer>().material = Mat(Neon(i), 2.8f, 0.2f, 0f);
            }
        }
    }

    Transform BaueBruder(string name, Vector3 pos, float groesse, Color haut, Color neon)
    {
        var wurzel = new GameObject(name); wurzel.transform.position = pos;
        void Teil(PrimitiveType typ, Vector3 p, Vector3 s, Material m, bool koll = false)
        {
            var go = GameObject.CreatePrimitive(typ);
            go.transform.SetParent(wurzel.transform, false);
            go.transform.localPosition = p; go.transform.localScale = s;
            if (!koll) Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().material = m;
        }
        var jacke = Mat(name == "Lemar" ? new Color(0.10f,0.28f,0.42f) : new Color(0.42f,0.12f,0.34f), 0.12f, 0.55f, 0.3f);
        Teil(PrimitiveType.Capsule, Vector3.zero, Vector3.one * groesse, jacke);
        Teil(PrimitiveType.Sphere, new Vector3(0, 1.08f * groesse, 0), Vector3.one * 0.54f * groesse, Mat(haut, 0f, 0.45f, 0f));
        // Haare/Locken als Kugel-Cluster, Schultern, Arme, Beine, Waffe, Neon-Streifen.
        for (int i = 0; i < 7; i++)
            Teil(PrimitiveType.Sphere, new Vector3(Zufall(-0.22f, 0.22f) * groesse,
                (1.28f + Zufall(0f, 0.16f)) * groesse, Zufall(-0.2f, 0.2f) * groesse),
                Vector3.one * 0.30f * groesse, Mat(new Color(0.05f, 0.035f, 0.03f), 0f, 0.7f, 0f));
        Teil(PrimitiveType.Cube, new Vector3(0, 0.42f * groesse, 0), new Vector3(0.95f, 0.35f, 0.55f) * groesse, jacke);
        Teil(PrimitiveType.Capsule, new Vector3(-0.62f * groesse, 0.05f, 0.18f), new Vector3(0.34f, 0.62f, 0.34f) * groesse, jacke);
        Teil(PrimitiveType.Capsule, new Vector3(0.62f * groesse, 0.05f, 0.30f), new Vector3(0.34f, 0.62f, 0.34f) * groesse, jacke);
        Teil(PrimitiveType.Capsule, new Vector3(-0.28f * groesse, -0.95f * groesse, 0), new Vector3(0.38f, 0.62f, 0.38f) * groesse, Mat(new Color(0.05f, 0.05f, 0.09f), 0f, 0.6f, 0.2f));
        Teil(PrimitiveType.Capsule, new Vector3(0.28f * groesse, -0.95f * groesse, 0), new Vector3(0.38f, 0.62f, 0.38f) * groesse, Mat(new Color(0.05f, 0.05f, 0.09f), 0f, 0.6f, 0.2f));
        Teil(PrimitiveType.Cube, new Vector3(0.45f * groesse, 0.18f, 0.75f * groesse), new Vector3(0.16f, 0.22f, 1.05f) * groesse, metallMat);
        Teil(PrimitiveType.Cube, new Vector3(0, 0.28f, -0.44f * groesse), new Vector3(0.58f, 0.13f, 0.07f) * groesse, Mat(neon, 2.8f, 0.25f, 0f));
        Teil(PrimitiveType.Cube, new Vector3(0, 0.05f, -0.52f*groesse), new Vector3(0.62f,0.85f,0.24f)*groesse, Mat(neon*0.55f, 0.8f, 0.6f, 0.3f));
        Teil(PrimitiveType.Sphere, new Vector3(-0.14f*groesse, 1.12f*groesse, 0.25f*groesse), Vector3.one*0.09f*groesse, Mat(Color.white, 0.6f, 0.2f, 0f));
        Teil(PrimitiveType.Sphere, new Vector3(0.14f*groesse, 1.12f*groesse, 0.25f*groesse), Vector3.one*0.09f*groesse, Mat(Color.white, 0.6f, 0.2f, 0f));
        Teil(PrimitiveType.Cube, new Vector3(-0.28f*groesse, -1.62f*groesse, 0.10f*groesse), new Vector3(0.34f,0.16f,0.62f)*groesse, Mat(neon, 1.2f, 0.5f, 0f));
        Teil(PrimitiveType.Cube, new Vector3(0.28f*groesse, -1.62f*groesse, 0.10f*groesse), new Vector3(0.34f,0.16f,0.62f)*groesse, Mat(neon, 1.2f, 0.5f, 0f));
        var licht = wurzel.AddComponent<Light>();
        licht.type = LightType.Point; licht.color = neon; licht.intensity = 1.0f; licht.range = 8f;
        return wurzel.transform;
    }

    void BaueGegnerRunde()
    {
        // Weniger, staerker, interessanter: keine Gegnerflut.
        string[] arten = { "Patrouille", "Patrouille", "Elite", "Netzläufer", "Cyberpsycho", "Boss Vex" };
        int anzahl = Mathf.Min(arten.Length, 4 + ebene);
        for (int i = 0; i < anzahl; i++)
        {
            string art = arten[i];
            bool boss = art.StartsWith("Boss"), elite = art == "Elite" || art == "Cyberpsycho" || boss;
            var g = new GameObject(art);
            float w = Zufall(0, Mathf.PI * 2f), r = Zufall(30f, 78f);
            g.transform.position = new Vector3(Mathf.Cos(w) * r, 1.1f, Mathf.Sin(w) * r);
            float skala = boss ? 1.55f : elite ? 1.28f : 1.05f;
            g.transform.localScale = Vector3.one * skala;
            var koerper = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            koerper.transform.SetParent(g.transform, false);
            Color farbe = boss ? new Color(0.38f, 0.05f, 0.24f)
                : art == "Netzläufer" ? new Color(0.10f, 0.16f, 0.38f)
                : art == "Cyberpsycho" ? new Color(0.42f, 0.16f, 0.05f)
                : new Color(0.17f, 0.06f, 0.10f);
            var mat = Mat(farbe, elite ? 0.9f : 0.35f, 0.55f, 0.55f);
            koerper.GetComponent<Renderer>().material = mat;
            var kopf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            kopf.transform.SetParent(g.transform, false);
            kopf.transform.localPosition = new Vector3(0, 1.12f, 0);
            kopf.transform.localScale = Vector3.one * 0.52f;
            kopf.GetComponent<Renderer>().material = Mat(new Color(0.62f, 0.48f, 0.40f), 0f, 0.45f, 0f);
            var visier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visier.transform.SetParent(g.transform, false);
            visier.transform.localPosition = new Vector3(0, 1.16f, 0.27f);
            visier.transform.localScale = new Vector3(0.46f, 0.13f, 0.08f);
            Destroy(visier.GetComponent<Collider>());
            visier.GetComponent<Renderer>().material = Mat(new Color(1f, 0.18f, 0.25f), 3.2f, 0.2f, 0f);
            var waffe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waffe.transform.SetParent(g.transform, false);
            waffe.transform.localPosition = new Vector3(0.48f, 0.15f, 0.65f);
            waffe.transform.localScale = new Vector3(0.15f, 0.2f, 1.0f);
            Destroy(waffe.GetComponent<Collider>());
            waffe.GetComponent<Renderer>().material = metallMat;
            var balkenBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            balkenBg.transform.SetParent(g.transform, false);
            balkenBg.transform.localPosition = new Vector3(0, 1.85f, 0);
            balkenBg.transform.localScale = new Vector3(1.5f, 0.14f, 0.05f);
            Destroy(balkenBg.GetComponent<Collider>());
            balkenBg.GetComponent<Renderer>().material = Mat(new Color(0.08f, 0.02f, 0.04f), 0.4f, 0.3f, 0f);
            var balken = GameObject.CreatePrimitive(PrimitiveType.Cube);
            balken.transform.SetParent(g.transform, false);
            balken.transform.localPosition = new Vector3(0, 1.86f, -0.04f);
            balken.transform.localScale = new Vector3(1.44f, 0.10f, 0.05f);
            Destroy(balken.GetComponent<Collider>());
            balken.GetComponent<Renderer>().material = Mat(new Color(1f, 0.25f, 0.4f), 1.8f, 0.3f, 0f);
            float hp = boss ? 650f : art == "Cyberpsycho" ? 420f : art == "Elite" ? 340f
                : art == "Netzläufer" ? 240f : 180f;
            var geg = new Gegner { t = g.transform, art = art, hp = hp, maxHp = hp,
                tempo = boss ? 3.6f : art == "Cyberpsycho" ? 5.2f : 3.1f,
                schaden = boss ? 20f : elite ? 15f : 10f, ziel = g.transform.position,
                rend = koerper.GetComponent<Renderer>(), mat = mat, basisFarbe = farbe,
                hpBalken = balken.transform, elite = elite };
            gegner.Add(geg);
            hackZiele.Add(new HackZiel { t = g.transform, name = art, gegner = geg,
                rend = koerper.GetComponent<Renderer>() });
        }
    }


    Transform BaueNpcFigur(string name, Vector3 pos, Color farbe, Color neon, float skala = 1f)
    {
        var wurzel = new GameObject(name); wurzel.transform.position = pos;
        wurzel.transform.localScale = Vector3.one * skala;
        var koerper = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        koerper.transform.SetParent(wurzel.transform, false);
        koerper.GetComponent<Renderer>().material = Mat(farbe, 0.25f, 0.55f, 0.4f);
        var kopf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        kopf.transform.SetParent(wurzel.transform, false);
        kopf.transform.localPosition = new Vector3(0, 1.12f, 0);
        kopf.transform.localScale = Vector3.one * 0.52f;
        kopf.GetComponent<Renderer>().material = Mat(new Color(0.72f,0.58f,0.48f), 0f, 0.45f, 0f);
        var streifen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        streifen.transform.SetParent(wurzel.transform, false);
        streifen.transform.localPosition = new Vector3(0, 0.35f, 0.42f);
        streifen.transform.localScale = new Vector3(0.62f, 0.14f, 0.07f);
        Destroy(streifen.GetComponent<Collider>());
        streifen.GetComponent<Renderer>().material = Mat(neon, 2.4f, 0.25f, 0f);
        return wurzel.transform;
    }

    void BaueFraktionenUndUmwelt()
    {
        // Fraktionen: Polizei, Gang, Zivilisten/Händler mit Routinen und Ruf.
        for (int i = 0; i < 8; i++)
        {
            float w = Zufall(0, Mathf.PI*2f), r = Zufall(18f, 85f);
            var pos = new Vector3(Mathf.Cos(w)*r, 1.05f, Mathf.Sin(w)*r);
            bool haendler = i < 2;
            var t = BaueNpcFigur(haendler ? "Händler" : "Zivilist", pos,
                haendler ? new Color(0.08f,0.28f,0.22f) : new Color(0.22f,0.22f,0.30f),
                haendler ? new Color(0.2f,1f,0.65f) : new Color(0.7f,0.8f,1f));
            npcs.Add(new Npc { t = t, fraktion = haendler ? "Händler" : "Zivil", ziel = pos,
                rend = t.GetComponentInChildren<Renderer>() });
        }
        for (int i = 0; i < 2; i++)
        {
            float w = Zufall(0, Mathf.PI*2f);
            var pos = new Vector3(Mathf.Cos(w)*55f, 1.1f, Mathf.Sin(w)*55f);
            var t = BaueNpcFigur("Polizei", pos, new Color(0.06f,0.14f,0.38f),
                new Color(0.25f,0.55f,1f), 1.12f);
            npcs.Add(new Npc { t = t, fraktion = "Polizei", hp = 260f, ziel = pos,
                rend = t.GetComponentInChildren<Renderer>() });
            var pos2 = new Vector3(Mathf.Cos(w+0.7f)*62f, 1.1f, Mathf.Sin(w+0.7f)*62f);
            var t2 = BaueNpcFigur("Gang", pos2, new Color(0.32f,0.08f,0.30f),
                new Color(1f,0.25f,0.75f), 1.08f);
            npcs.Add(new Npc { t = t2, fraktion = "Gang", hp = 230f, ziel = pos2,
                rend = t2.GetComponentInChildren<Renderer>() });
        }
        // Umwelt: explosive Fässer, hackbare Automaten und Tore.
        for (int i = 0; i < 10; i++)
        {
            float w = Zufall(0, Mathf.PI*2f), r = Zufall(16f, 95f);
            var pos = new Vector3(Mathf.Cos(w)*r, 0.85f, Mathf.Sin(w)*r);
            var fass = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fass.name = "Explosives Fass"; fass.transform.position = pos;
            fass.transform.localScale = new Vector3(0.95f, 0.85f, 0.95f);
            fass.GetComponent<Renderer>().material = Mat(new Color(0.75f,0.22f,0.05f), 0.8f, 0.5f, 0.5f);
            umwelt.Add(new Umwelt { t = fass.transform, art = "Fass", hp = 35f });
            deckungen.Add(pos);
        }
        for (int i = 0; i < 6; i++)
        {
            float w = Zufall(0, Mathf.PI*2f), r = Zufall(20f, 90f);
            var pos = new Vector3(Mathf.Cos(w)*r, 1.25f, Mathf.Sin(w)*r);
            bool tor = i >= 4;
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = tor ? "Sicherheitstor" : "Verkaufsautomat";
            obj.transform.position = pos;
            obj.transform.rotation = Quaternion.Euler(0, Zufall(0,360f), 0);
            obj.transform.localScale = tor ? new Vector3(5.5f,2.6f,0.35f) : new Vector3(1.5f,2.5f,0.9f);
            obj.GetComponent<Renderer>().material = Mat(tor ? new Color(0.12f,0.16f,0.28f)
                : new Color(0.05f,0.30f,0.38f), 0.9f, 0.6f, 0.6f);
            var u = new Umwelt { t = obj.transform, art = tor ? "Tor" : "Automat", hp = 80f };
            umwelt.Add(u);
            hackZiele.Add(new HackZiel { t = obj.transform, name = obj.name,
                rend = obj.GetComponent<Renderer>() });
        }
    }

    Transform MissionsMarker(Vector3 pos, Color farbe, string name)
    {
        var wurzel = new GameObject(name); wurzel.transform.position = pos;
        var säule = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        säule.transform.SetParent(wurzel.transform, false);
        säule.transform.localPosition = new Vector3(0, 7f, 0);
        säule.transform.localScale = new Vector3(1.6f, 7f, 1.6f);
        Destroy(säule.GetComponent<Collider>());
        var c = farbe; c.a = 0.20f;
        säule.GetComponent<Renderer>().material = TransparentMat(c, verlaufTex);
        var kern = GameObject.CreatePrimitive(PrimitiveType.Cube);
        kern.transform.SetParent(wurzel.transform, false);
        kern.transform.localPosition = new Vector3(0, 1.2f, 0);
        kern.transform.localScale = new Vector3(1.1f, 1.6f, 1.1f);
        kern.GetComponent<Renderer>().material = Mat(farbe, 2.2f, 0.4f, 0.5f);
        var licht = wurzel.AddComponent<Light>();
        licht.type = LightType.Point; licht.color = farbe; licht.intensity = 1.6f; licht.range = 13f;
        return wurzel.transform;
    }

    void ErzeugeMissionen()
    {
        missionen.Clear();
        Gegner ziel = null;
        foreach (var g in gegner) if (g.elite) { ziel = g; break; }
        if (ziel == null && gegner.Count > 0) ziel = gegner[0];
        if (ziel != null)
            missionen.Add(new Mission { typ = "Zielperson", zielGegner = ziel, belohnung = 220,
                titel = "Zielperson: " + ziel.art + " neutralisieren",
                wege = "Kämpfen, per Quickhack abschalten oder nah ran + R bestechen (150 Credits)" });
        float w1 = Zufall(0, Mathf.PI*2f);
        var datenPos = new Vector3(Mathf.Cos(w1)*48f, 0, Mathf.Sin(w1)*48f);
        missionen.Add(new Mission { typ = "Daten", belohnung = 180,
            zielObjekt = MissionsMarker(datenPos, new Color(0.1f,0.9f,1f), "Datenkern"),
            titel = "Datenkern stehlen",
            wege = "Nah ran + R kopieren, oder im Scan anklicken + Quickhack aus der Ferne" });
        float w2 = w1 + Zufall(1.6f, 3.4f);
        var gefPos = new Vector3(Mathf.Cos(w2)*56f, 0, Mathf.Sin(w2)*56f);
        var kaefig = MissionsMarker(gefPos, new Color(1f,0.75f,0.2f), "Gefangenenkäfig");
        var gefangener = BaueNpcFigur("Gefangener", gefPos + new Vector3(2.2f,1.05f,0),
            new Color(0.30f,0.26f,0.16f), new Color(1f,0.8f,0.3f), 0.95f);
        missionen.Add(new Mission { typ = "Gefangener", belohnung = 200, zielObjekt = kaefig,
            titel = "Gefangenen befreien",
            wege = "Nah ran + R Schloss knacken, oder Käfig im Scan hacken. Belohnung + Zivil-Ruf" });
        foreach (var m in missionen)
            if (m.zielObjekt != null)
                hackZiele.Add(new HackZiel { t = m.zielObjekt, name = m.titel });
        ZeigeBanner("EBENE " + ebene + " — 3 Missionen, jeder Weg zählt");
    }

    void MissionAbschließen(Mission m, string wie)
    {
        if (m == null || m.erledigt) return;
        m.erledigt = true;
        credits += m.belohnung; xp += 40; SpieleSfx(sfxMission);
        if (xp >= spielerStufe * 120) { xp -= spielerStufe * 120; spielerStufe++;
            lemarHp = Mathf.Min(160f, lemarHp + 35f); lianHp = Mathf.Min(160f, lianHp + 35f); }
        ZeigeBanner("MISSION ERFÜLLT (" + wie + ") +" + m.belohnung + " Credits, +40 XP");
        if (missionen.TrueForAll(x => x.erledigt)) ZeigeTraitAuswahl();
    }

    void ZeigeTraitAuswahl()
    {
        traitOffen = true;
        if (traitPanel != null) traitPanel.SetActive(true);
        ZeigeBanner("Alle Missionen geschafft — Trait wählen (Tradeoff!)");
    }

    void WaehleTrait(int i)
    {
        if (i == 0) { ramMax += 4f; ram = ramMax; traceFaktor += 0.45f;
            ZeigeBanner("Trait: Tiefenlink — +4 RAM, aber Trace steigt schneller"); }
        else if (i == 1) { tempoFaktor += 0.16f; hitzeFaktor += 0.5f;
            ZeigeBanner("Trait: Frostläufer — schneller, aber lauter (mehr Hitze)"); }
        else { schadenFaktor += 0.25f; lemarHp = Mathf.Max(35f, lemarHp - 15f);
            lianHp = Mathf.Max(35f, lianHp - 15f);
            ZeigeBanner("Trait: Glasherz — +25% Schaden, Brüder angeschlagen"); }
        traitOffen = false;
        if (traitPanel != null) traitPanel.SetActive(false);
        NaechsteEbene();
    }

    void NaechsteEbene()
    {
        ebene++; rng = new System.Random(seed + ebene * 7919);
        foreach (var g in gegner) if (g.t != null) Destroy(g.t.gameObject);
        gegner.Clear();
        hackZiele.RemoveAll(z => z.gegner != null || z.name.Contains("Datenkern")
            || z.name.Contains("Gefangenen") || z.name.Contains("Zielperson"));
        BaueGegnerRunde();
        ErzeugeMissionen();
        hitze = Mathf.Max(0f, hitze - 25f);
        ZeigeBanner("EBENE " + ebene + " — Big Quest: Brüder-Frostbund stärken (Vertrauen " + vertrauen.ToString("0") + ")");
    }

    void SchadensZahlZeigen(Vector3 pos, float wert, Color farbe)
    {
        var go = new GameObject("Schadenszahl");
        go.transform.position = pos + Vector3.up * 2.3f + new Vector3(Zufall(-0.5f,0.5f), 0, 0);
        var tm = go.AddComponent<TextMesh>();
        tm.text = Mathf.RoundToInt(wert).ToString();
        tm.fontSize = 64; tm.characterSize = 0.055f; tm.anchor = TextAnchor.MiddleCenter;
        tm.color = farbe; tm.fontStyle = FontStyle.Bold;
        schadensZahlen.Add(new SchadensZahl { t = go.transform, timer = 0.85f });
    }

    void ExplodiereFass(Umwelt u)
    {
        if (!u.aktiv) return;
        u.aktiv = false;
        Vector3 pos = u.t.position;
        ZeigeBanner("FASS EXPLODIERT — Umwelt als Waffe"); SpieleSfx(sfxExplosion);
        kameraKick = Mathf.Max(kameraKick, 0.55f);
        hitstopTimer = Mathf.Max(hitstopTimer, 0.05f);
        for (int i = gegner.Count - 1; i >= 0; i--)
            if (Vector3.Distance(pos, gegner[i].t.position) < 11f)
                SchadenGegner(gegner[i], 150f);
        foreach (var n in npcs)
            if (n.t != null && Vector3.Distance(pos, n.t.position) < 11f) n.hp -= 120f;
        if (Vector3.Distance(pos, lemar.position) < 7f) SchadenBruder(lemar, 16f);
        if (Vector3.Distance(pos, lian.position) < 7f) SchadenBruder(lian, 16f);
        Destroy(u.t.gameObject);
    }

    void BaueKamera()
    {
        var go = new GameObject("Kamera");
        cam = go.AddComponent<Camera>();
        cam.backgroundColor = new Color(0.015f, 0.03f, 0.09f);
        cam.farClipPlane = 1500f; cam.nearClipPlane = 0.25f; cam.fieldOfView = 58f;
        cam.allowHDR = true;
        go.AddComponent<AudioListener>();
        var layer = go.AddComponent<PostProcessLayer>();
        layer.volumeLayer = 1;
        layer.Init(Resources.Load<PostProcessResources>("NeonPostResources")); layer.antialiasingMode = PostProcessLayer.Antialiasing.FastApproximateAntialiasing;
        var profil = ScriptableObject.CreateInstance<PostProcessProfile>();
        bloom = profil.AddSettings<Bloom>();
        bloom.enabled.Override(true); bloom.intensity.Override(1.55f);
        bloom.threshold.Override(0.72f); bloom.softKnee.Override(0.65f);
        var vignette = profil.AddSettings<Vignette>();
        vignette.enabled.Override(true); vignette.intensity.Override(0.28f);
        var grading = profil.AddSettings<ColorGrading>();
        grading.enabled.Override(true); grading.postExposure.Override(0.25f);
        grading.saturation.Override(28f); grading.contrast.Override(14f);
        var ao = profil.AddSettings<AmbientOcclusion>();
        ao.enabled.Override(true); ao.intensity.Override(0.75f);
        postVolume = go.AddComponent<PostProcessVolume>();
        postVolume.isGlobal = true; postVolume.profile = profil; postVolume.priority = 10f;
        kameraZiel = new GameObject("KameraZiel").transform;
        KameraFolgen(10f, true);
    }

    void BaueWetter()
    {
        // Welt-Partikel mit Tiefe/Wind/Parallax, nicht an Kamera geklebt, weiche Punkte.
        var go = new GameObject("WetterSchneeHagel");
        wetter = go.AddComponent<ParticleSystem>();
        var main = wetter.main;
        main.loop = true; main.startLifetime = 4.5f; main.startSpeed = 2.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.20f);
        main.startColor = new Color(0.85f, 0.92f, 1f, 0.82f);
        main.maxParticles = 4200; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.55f;
        var emission = wetter.emission; emission.rateOverTime = 850f;
        var shape = wetter.shape;
        shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(150f, 4f, 150f);
        var velocity = wetter.velocityOverLifetime; velocity.enabled = true;
        velocity.x = new ParticleSystem.MinMaxCurve(-2.4f, -0.8f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1.2f, -0.4f);
        velocity.z = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
        var noise = wetter.noise; noise.enabled = true; noise.strength = 0.65f; noise.frequency = 0.35f;
        var rend = wetter.GetComponent<ParticleSystemRenderer>();
        rend.material = TransparentMat(new Color(0.9f, 0.95f, 1f, 0.85f), weichTex);
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        go.transform.position = new Vector3(0, 34f, 0);
        wetter.Play();
    }

    Text NeuerText(Transform eltern, string inhalt, int groesse, Vector2 pos,
        TextAnchor anker = TextAnchor.MiddleCenter, Vector2? groesseBox = null)
    {
        var go = new GameObject("Text"); go.transform.SetParent(eltern, false);
        var t = go.AddComponent<Text>();
        t.text = inhalt; t.fontSize = groesse; t.alignment = anker;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.color = Color.white; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = groesseBox ?? new Vector2(1300, 240);
        return t;
    }
    GameObject NeuesPanel(Transform eltern, string name, Color farbe)
    {
        var go = new GameObject(name); go.transform.SetParent(eltern, false);
        var bild = go.AddComponent<Image>(); bild.color = farbe;
        bild.rectTransform.anchorMin = Vector2.zero; bild.rectTransform.anchorMax = Vector2.one;
        bild.rectTransform.offsetMin = bild.rectTransform.offsetMax = Vector2.zero;
        return go;
    }
    Button NeuerButton(Transform eltern, string text, Vector2 pos, Action aktion)
    {
        var go = new GameObject("Button " + text); go.transform.SetParent(eltern, false);
        var bild = go.AddComponent<Image>();
        bild.color = new Color(0.03f, 0.16f, 0.26f, 0.92f);
        var rt = bild.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(460, 64);
        var button = go.AddComponent<Button>();
        button.targetGraphic = bild; button.transition = Selectable.Transition.ColorTint;
        var farben = button.colors;
        farben.highlightedColor = new Color(0.08f, 0.38f, 0.55f, 1f);
        farben.pressedColor = new Color(0.85f, 0.25f, 0.65f, 1f);
        button.colors = farben;
        button.onClick.AddListener(() => { SpieleSfx(sfxKlick); aktion(); });
        var t = NeuerText(go.transform, text, 30, Vector2.zero);
        t.color = new Color(0.75f, 0.97f, 1f);
        return button;
    }

    void BaueUi()
    {
        var canvasGo = new GameObject("UI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        titelPanel = NeuesPanel(canvasGo.transform, "Hauptmenü", new Color(0.01f, 0.02f, 0.05f, 0.58f));
        var titel = NeuerText(titelPanel.transform,
            "NEON FROST\n<size=34>Lemar & Lian — Unity</size>", 104, new Vector2(0, 285));
        titel.color = new Color(0.55f, 0.95f, 1f);
        NeuerButton(titelPanel.transform, "SPIELEN", new Vector2(0, 105), StarteSpiel);
        NeuerButton(titelPanel.transform, "GRAFIK", new Vector2(0, 25),
            () => { grafikPanel.SetActive(true); titelPanel.SetActive(false); });
        NeuerButton(titelPanel.transform, "STEUERUNG", new Vector2(0, -55),
            () => { steuerPanel.SetActive(true); titelPanel.SetActive(false); });
        NeuerButton(titelPanel.transform, "BEENDEN", new Vector2(0, -135), () => Application.Quit());
        NeuerText(titelPanel.transform,
            "Maus sichtbar und klickbar. Mittlere Maustaste halten + ziehen: Kamera Draufsicht bis Fernsicht.",
            24, new Vector2(0, -235));

        grafikPanel = NeuesPanel(canvasGo.transform, "Grafik", new Color(0.01f, 0.03f, 0.07f, 0.88f));
        NeuerText(grafikPanel.transform, "GRAFIK", 64, new Vector2(0, 360));
        var grafikInfo = NeuerText(grafikPanel.transform, "", 28, new Vector2(0, 250));
        Action grafikText = () => grafikInfo.text =
            $"Qualität: {QualitySettings.names[QualitySettings.GetQualityLevel()]}   " +
            $"Bloom: {(bloom.enabled.value ? "An" : "Aus")}   Wetter: {(wetter.isPlaying ? "An" : "Aus")}\n" +
            $"Vollbild: {(Screen.fullScreen ? "An" : "Aus")}   Auflösung: {Screen.width}x{Screen.height}\n" +
            $"Musik: {musikLaut*100:0}%   SFX: {sfxLaut*100:0}%";
        grafikText();
        NeuerButton(grafikPanel.transform, "QUALITÄT WECHSELN", new Vector2(0, 130), () =>
        { QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length, true); grafikText(); });
        NeuerButton(grafikPanel.transform, "BLOOM AN/AUS", new Vector2(0, 50), () =>
        { bloom.enabled.Override(!bloom.enabled.value); grafikText(); });
        NeuerButton(grafikPanel.transform, "WETTER AN/AUS", new Vector2(0, -30), () =>
        { if (wetter.isPlaying) wetter.Stop(); else wetter.Play(); grafikText(); });
        NeuerButton(grafikPanel.transform, "VOLLBILD AN/AUS", new Vector2(0, -110), () =>
        { Screen.fullScreen = !Screen.fullScreen; grafikText(); });
        NeuerButton(grafikPanel.transform, "MUSIK LAUTER", new Vector2(-260, -215), () =>
        { musikLaut = Mathf.Clamp01(musikLaut + 0.1f); PlayerPrefs.SetFloat("MusikLaut", musikLaut); grafikText(); });
        NeuerButton(grafikPanel.transform, "MUSIK LEISER", new Vector2(260, -215), () =>
        { musikLaut = Mathf.Clamp01(musikLaut - 0.1f); PlayerPrefs.SetFloat("MusikLaut", musikLaut); grafikText(); });
        NeuerButton(grafikPanel.transform, "SFX LAUTER", new Vector2(-260, -295), () =>
        { sfxLaut = Mathf.Clamp01(sfxLaut + 0.1f); PlayerPrefs.SetFloat("SfxLaut", sfxLaut); SpieleSfx(sfxKlick); grafikText(); });
        NeuerButton(grafikPanel.transform, "SFX LEISER", new Vector2(260, -295), () =>
        { sfxLaut = Mathf.Clamp01(sfxLaut - 0.1f); PlayerPrefs.SetFloat("SfxLaut", sfxLaut); grafikText(); });
        NeuerButton(grafikPanel.transform, "ZURÜCK", new Vector2(0, -375), () =>
        { grafikPanel.SetActive(false); if (!gestartet) titelPanel.SetActive(true); else pausePanel.SetActive(true); });
        grafikPanel.SetActive(false);

        steuerPanel = NeuesPanel(canvasGo.transform, "Steuerung", new Color(0.01f, 0.03f, 0.07f, 0.90f));
        NeuerText(steuerPanel.transform, "STEUERUNG", 64, new Vector2(0, 385));
        var steuerInfo = NeuerText(steuerPanel.transform, "", 27, new Vector2(0, 120),
            TextAnchor.MiddleCenter, new Vector2(1500, 520));
        Action steuerText = () => steuerInfo.text =
            "WASD: Lemar    Pfeile/Gamepad: Lian    Shift: Dash\n" +
            "Maus: zielen, Linksklick: schießen\n" +
            "Mausrad drehen: Items/Waffen    Q/E: Items Alternative\n" +
            $"{kameraTaste} halten + Maus ziehen: Kamera schwenken/kippen (Draufsicht bis Fernsicht)\n" +
            "Alt + Mausrad: Kamera-Neigung    Rechte Maustaste halten + Maus: Schwenken\n" +
            "C: Schulterkamera/Draufsicht umschalten (Schulter: Maus umsehen, Fadenkreuz zielen)\n" +
            "Tab/F: Scan    Ziel anklicken (Schulter: Fadenkreuz)    1-4: Quickhacks\nR: interagieren/bestechen/stehlen/befreien    G: Ablenkung    Leertaste: Dash\n" +
            $"Kamera-Empfindlichkeit: {kameraSens:0.0}    Invertiert: {(kameraInvert ? "Ja" : "Nein")}";
        steuerText();
        NeuerButton(steuerPanel.transform, "KAMERA-TASTE ÄNDERN", new Vector2(-260, -215), () =>
        { warteAufTaste = true; steuerInfo.text = "Jetzt neue Kamera-Halten-Taste drücken ..."; });
        NeuerButton(steuerPanel.transform, "EMPFINDLICHKEIT +", new Vector2(260, -215), () =>
        { kameraSens = Mathf.Clamp(kameraSens + 0.2f, 0.4f, 2.4f);
          PlayerPrefs.SetFloat("KameraSens", kameraSens); steuerText(); });
        NeuerButton(steuerPanel.transform, "INVERTIEREN AN/AUS", new Vector2(-260, -295), () =>
        { kameraInvert = !kameraInvert; PlayerPrefs.SetInt("KameraInvert", kameraInvert ? 1 : 0); steuerText(); });
        NeuerButton(steuerPanel.transform, "ZURÜCK", new Vector2(260, -295), () =>
        { steuerPanel.SetActive(false); if (!gestartet) titelPanel.SetActive(true); else pausePanel.SetActive(true); });
        steuerPanel.SetActive(false);

        pausePanel = NeuesPanel(canvasGo.transform, "Pause", new Color(0.01f, 0.02f, 0.05f, 0.72f));
        NeuerText(pausePanel.transform, "PAUSE", 72, new Vector2(0, 250));
        NeuerButton(pausePanel.transform, "WEITER", new Vector2(0, 105), () => SetzePause(false));
        NeuerButton(pausePanel.transform, "GRAFIK", new Vector2(0, 25), () =>
        { pausePanel.SetActive(false); grafikPanel.SetActive(true); });
        NeuerButton(pausePanel.transform, "STEUERUNG", new Vector2(0, -55), () =>
        { pausePanel.SetActive(false); steuerPanel.SetActive(true); });
        NeuerButton(pausePanel.transform, "HAUPTMENÜ", new Vector2(0, -135), () =>
        { gestartet = false; pausiert = false; pausePanel.SetActive(false); titelPanel.SetActive(true); });
        pausePanel.SetActive(false);

        scanPanel = NeuesPanel(canvasGo.transform, "Scan", new Color(0.02f, 0.25f, 0.45f, 0.16f));
        scanPanel.GetComponent<Image>().raycastTarget = false;
        scanPanel.SetActive(false);
        HudPanel(canvasGo.transform, new Vector2(-560, 455), new Vector2(780, 190));
        HudPanel(canvasGo.transform, new Vector2(560, 445), new Vector2(760, 210));
        HudPanel(canvasGo.transform, new Vector2(-620, -460), new Vector2(640, 100));
        HudPanel(canvasGo.transform, new Vector2(560, -420), new Vector2(760, 240));
        hudText = NeuerText(canvasGo.transform, "", 25, new Vector2(-560, 455),
            TextAnchor.UpperLeft, new Vector2(740, 180));
        bannerText = NeuerText(canvasGo.transform, "", 44, new Vector2(0, 350));
        bannerText.color = new Color(1f, 0.75f, 0.95f);
        hackText = NeuerText(canvasGo.transform, "", 25, new Vector2(545, -405),
            TextAnchor.LowerRight, new Vector2(820, 230));
        itemText = NeuerText(canvasGo.transform, "", 27, new Vector2(-620, -455),
            TextAnchor.LowerLeft, new Vector2(620, 90));
        missionText = NeuerText(canvasGo.transform, "", 23, new Vector2(560, 445),
            TextAnchor.UpperRight, new Vector2(820, 300));
        missionText.color = new Color(0.85f, 0.95f, 1f);
        traitPanel = NeuesPanel(canvasGo.transform, "Traits", new Color(0.01f,0.03f,0.08f,0.88f));
        NeuerText(traitPanel.transform, "TRAIT WÄHLEN — jeder Vorteil hat einen Preis", 46, new Vector2(0, 300));
        traitInfo = NeuerText(traitPanel.transform,
            "1 Tiefenlink: +4 RAM, Trace steigt schneller\n" +
            "2 Frostläufer: +16% Tempo, mehr Hitze/lauter\n" +
            "3 Glasherz: +25% Schaden, Brüder angeschlagen", 30, new Vector2(0, 150));
        NeuerButton(traitPanel.transform, "1 TIEFENLINK", new Vector2(-520, -40), () => WaehleTrait(0));
        NeuerButton(traitPanel.transform, "2 FROSTLÄUFER", new Vector2(0, -40), () => WaehleTrait(1));
        NeuerButton(traitPanel.transform, "3 GLASHERZ", new Vector2(520, -40), () => WaehleTrait(2));
        traitPanel.SetActive(false);
        fadenkreuz = NeuerText(canvasGo.transform, "+", 44, Vector2.zero);
        fadenkreuz.color = new Color(0.55f, 0.97f, 1f, 0.95f);
        fadenkreuz.gameObject.SetActive(false);
        BaueNewsTicker(canvasGo.transform);
    }

    void StarteSpiel()
    {
        gestartet = true; pausiert = false;
        titelPanel.SetActive(false); grafikPanel.SetActive(false);
        steuerPanel.SetActive(false); pausePanel.SetActive(false);
        CursorAnwenden();
    }
    void CursorAnwenden()
    {
        bool locken = schulterModus && gestartet && !pausiert && !traitOffen;
        Cursor.visible = !locken;
        Cursor.lockState = locken ? CursorLockMode.Locked : CursorLockMode.None;
        if (fadenkreuz != null) fadenkreuz.gameObject.SetActive(schulterModus && gestartet && !pausiert);
    }
    void SetzePause(bool an)
    {
        pausiert = an; pausePanel.SetActive(an);
        grafikPanel.SetActive(false); steuerPanel.SetActive(false);
        CursorAnwenden();
    }
    void ZeigeBanner(string text)
    {
        if (bannerText != null) bannerText.text = text;
        NewsMelden(text);
        bannerTimer = 4f;
    }

    bool ersterFrame = true;
    void Update()
    {
        if (ersterFrame) { ersterFrame = false; }
        if (warteAufTaste)
        {
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
                if (Input.GetKeyDown(k) && k != KeyCode.Escape)
                { kameraTaste = k; warteAufTaste = false; steuerPanel.SetActive(false); steuerPanel.SetActive(true); break; }
            return;
        }
        if (!gestartet) { AudioUndEreignisse(Time.deltaTime); KameraFolgen(0.6f); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) SetzePause(!pausiert);
        if (pausiert) { AudioUndEreignisse(Time.deltaTime); return; }
        if (traitOffen)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) WaehleTrait(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) WaehleTrait(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) WaehleTrait(2);
            KameraFolgen(2f); return;
        }
        // Hitstop: kurzer Zeit-Stopp bei Treffern, Game Feel statt Zahlen.
        if (hitstopTimer > 0f)
        {
            hitstopTimer -= Time.unscaledDeltaTime;
            Time.timeScale = hitstopTimer > 0f ? 0.06f : 1f;
        }
        else Time.timeScale = 1f;
        float dt = Time.deltaTime;
        // Input-Buffering: Dash/Schuss kurz vor Cooldown-Ende gedrueckt zählt.
        if (Input.GetMouseButtonDown(0)) schussBuffer = 0.18f; else schussBuffer -= dt;
        if (Input.GetKeyDown(KeyCode.Space)) dashBuffer = 0.20f; else dashBuffer -= dt;
        dashCooldown -= dt; ablenkCooldown -= dt; ablenkTimer -= dt;
        kameraKick = Mathf.Max(0f, kameraKick - dt * 2.6f);
        AudioUndEreignisse(dt);
        KameraSteuerung(dt);
        Bewege(lemar, new Vector2(
            (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
            (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0)));
        var lianAchse = new Vector2(
            (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0)
                + Input.GetAxis("Horizontal"),
            (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0)
                + Input.GetAxis("Vertical"));
        if (schulterModus && lianAchse.sqrMagnitude < 0.04f)
        {
            // Koop-Bruder folgt sichtbar an der Seite, bleibt im Bild.
            Vector3 seite = new Vector3(Mathf.Cos(schulterYaw * Mathf.Deg2Rad), 0,
                -Mathf.Sin(schulterYaw * Mathf.Deg2Rad));
            Vector3 zielFolge = lemar.position - seite * 2.6f
                - new Vector3(Mathf.Sin(schulterYaw * Mathf.Deg2Rad), 0,
                    Mathf.Cos(schulterYaw * Mathf.Deg2Rad)) * 1.2f;
            Vector3 diff = zielFolge - lian.position; diff.y = 0;
            if (diff.magnitude > 0.7f)
                Bewege(lian, new Vector2(Vector3.Dot(diff.normalized, seite),
                    Vector3.Dot(diff.normalized, new Vector3(Mathf.Sin(schulterYaw * Mathf.Deg2Rad), 0,
                        Mathf.Cos(schulterYaw * Mathf.Deg2Rad)))));
        }
        else Bewege(lian, Vector2.ClampMagnitude(lianAchse, 1f));
        BrüderSystem(dt);
        FraktionenKi(dt);
        Interaktionen(dt);
        GegnerKi(dt);
        Netzläufer(dt);
        Nahkampf(dt);
        Schießen(dt);
        NewsTickerUpdate(dt);
        AusgangUpdate(dt);
        Projektile(dt);
        KameraFolgen(4.5f);
        fadeTimer -= dt; if (fadeTimer <= 0f) { fadeTimer = 0.25f; GebäudeAusblenden(); }
        if (wetter != null)
        {
            var mitte = (lemar.position + lian.position) * 0.5f;
            wetter.transform.position = new Vector3(mitte.x, 34f, mitte.z);
        }
        ram = Mathf.Min(ramMax, ram + dt * 0.85f);
        trace = Mathf.Max(0f, trace - dt * (scanAktiv ? 0.4f : 2.2f));
        for (int i = 0; i < 4; i++) hackCooldown[i] = Mathf.Max(0f, hackCooldown[i] - dt);
        if (bannerTimer > 0f) { bannerTimer -= dt; if (bannerTimer <= 0f) bannerText.text = ""; }
        hudText.text =
            $"Ebene {ebene} · Jahr {1+(ebene-1)/4} · {Jahreszeit()}   Credits {credits}\n" +
            $"Polizei {new string('★', polizeiSterne)}{new string('☆', 6-polizeiSterne)}  Hitze {hitze:0}%\n" +
            $"Lemar {lemarHp:0} HP   Lian {lianHp:0} HP   Vertrauen {vertrauen:0}\n" +
            $"Gegner: {gegner.Count} (wenige, stark)   Stufe {spielerStufe} XP {xp}\n" +
            $"Ruf Polizei {rufPolizei:0}  Gang {rufGang:0}  Zivil {rufZivil:0}";
        itemText.text = $"Item [Mausrad/Q/E]: {items[itemIndex]}   R: Interagieren   Rechtsklick: Nahkampf   G: Ablenkung";
        var mb = new System.Text.StringBuilder();
        mb.AppendLine("MISSIONEN · Frostbund Vertrauen " + vertrauen.ToString("0"));
        foreach (var m in missionen)
            mb.AppendLine((m.erledigt ? "[x] " : "[ ] ") + m.titel);
        missionText.text = mb.ToString();
        for (int i = schadensZahlen.Count - 1; i >= 0; i--)
        {
            var z = schadensZahlen[i]; z.timer -= dt;
            if (z.t == null || z.timer <= 0f)
            { if (z.t != null) Destroy(z.t.gameObject); schadensZahlen.RemoveAt(i); continue; }
            z.t.position += Vector3.up * dt * 2.4f;
            z.t.LookAt(cam.transform);
        }
        string zielText = gewaehltesZiel == null ? "kein Ziel"
            : gewaehltesZiel.name + (gewaehltesZiel.gegner != null
                ? $" {gewaehltesZiel.gegner.hp:0}/{gewaehltesZiel.gegner.maxHp:0} HP" : "");
        hackText.text =
            $"RAM {ram:0.0}/{ramMax:0}   Trace {trace:0}%\n" +
            (scanAktiv ? $"SCAN AKTIV — Ziel: {zielText}\n" : "Tab/F: Scan\n") +
            $"1 Kurzschluss {hackKosten[0]:0}  2 Überhitzung {hackKosten[1]:0}\n" +
            $"3 Waffenstörung {hackKosten[2]:0}  4 Systemreset {hackKosten[3]:0}";
        if (autoTest)
        {
            testTimer += dt;
            if (screenshotPfad.Length == 0 && !schulterModus) kameraPitch = Mathf.Lerp(52f, 18f, Mathf.Clamp01(testTimer / 2.5f));
            if (testTimer > 1.6f && screenshotPfad.Length > 0)
            {
                ScreenCapture.CaptureScreenshot(screenshotPfad);
                screenshotPfad = "";
            }
            if (testTimer > 2.6f) Application.Quit();
        }
    }

    void KameraSteuerung(float dt)
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            schulterModus = !schulterModus;
            if (schulterModus) { schulterYaw = kameraYaw; }
            else kameraYaw = schulterYaw;
            CursorAnwenden();
            ZeigeBanner(schulterModus ? "SCHULTERKAMERA — Maus umsehen, C zurück"
                                      : "DRAUFSICHT — mittlere Maustaste Kamera");
        }
        if (schulterModus)
        {
            schulterYaw += Input.GetAxis("Mouse X") * 2.4f * kameraSens;
            schulterPitch = Mathf.Clamp(schulterPitch
                + Input.GetAxis("Mouse Y") * 2.0f * kameraSens * (kameraInvert ? -1f : 1f), -38f, 48f);
            kameraYaw = schulterYaw;
            float radS = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(radS) > 0.01f)
                itemIndex = (itemIndex + (radS > 0 ? 1 : items.Length - 1)) % items.Length;
            if (Input.GetKeyDown(KeyCode.Q)) itemIndex = (itemIndex + items.Length - 1) % items.Length;
            if (Input.GetKeyDown(KeyCode.E)) itemIndex = (itemIndex + 1) % items.Length;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 68f, dt * 6f);
            return;
        }
        float rad = Input.GetAxis("Mouse ScrollWheel");
        bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        if (alt && Mathf.Abs(rad) > 0.01f)
            kameraPitch = Mathf.Clamp(kameraPitch - rad * 90f * kameraSens, 10f, 84f);
        else if (Mathf.Abs(rad) > 0.01f)
            itemIndex = (itemIndex + (rad > 0 ? 1 : items.Length - 1)) % items.Length;
        if (Input.GetKeyDown(KeyCode.Q)) itemIndex = (itemIndex + items.Length - 1) % items.Length;
        if (Input.GetKeyDown(KeyCode.E)) itemIndex = (itemIndex + 1) % items.Length;
        bool kameraHalten = Input.GetKey(kameraTaste) || Input.GetMouseButton(2);
        bool rechtsHalten = false; // Rechtsklick = Nahkampf
        if (kameraHalten || rechtsHalten)
        {
            float mx = Input.GetAxis("Mouse X") * 3.2f * kameraSens;
            float my = Input.GetAxis("Mouse Y") * 3.2f * kameraSens * (kameraInvert ? -1f : 1f);
            kameraYaw += mx;
            if (kameraHalten) kameraPitch = Mathf.Clamp(kameraPitch + my, 10f, 84f);
        }
        // Gamepad rechter Stick: Achsen 4/5 falls vorhanden.
        try
        {
            kameraYaw += Input.GetAxis("Joystick1Axis4") * 55f * dt;
            kameraPitch = Mathf.Clamp(kameraPitch + Input.GetAxis("Joystick1Axis5") * 45f * dt, 10f, 84f);
        } catch { }
        // Nahe Draufsicht = naeher, Fernsicht = weiter zurück + Horizont/Skyline.
        float t = Mathf.InverseLerp(84f, 10f, kameraPitch);
        kameraDistanz = Mathf.Lerp(26f, 62f, t);
        cam.fieldOfView = Mathf.Lerp(52f, 68f, t);
    }

    void KameraFolgen(float staerke, bool sofort = false)
    {
        if (cam == null || lemar == null) return;
        if (schulterModus && gestartet) { SchulterKameraFolgen(sofort); return; }
        Vector3 mitte = (lemar.position + lian.position) * 0.5f;
        kameraZiel.position = sofort ? mitte
            : Vector3.Lerp(kameraZiel.position, mitte, staerke * Time.deltaTime);
        float pitchRad = kameraPitch * Mathf.Deg2Rad;
        float yawRad = kameraYaw * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(
            -Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
            Mathf.Sin(pitchRad),
            -Mathf.Cos(yawRad) * Mathf.Cos(pitchRad)) * kameraDistanz;
        Vector3 soll = kameraZiel.position + offset + Vector3.up * 2f;
        soll.y = Mathf.Max(soll.y, 3.2f);
        cam.transform.position = sofort ? soll
            : Vector3.Lerp(cam.transform.position, soll, Mathf.Max(staerke, 2.5f) * Time.deltaTime);
        Vector3 blick = kameraZiel.position + Vector3.up * 1.6f
            + new Vector3(Mathf.Sin(yawRad), 0, Mathf.Cos(yawRad))
              * Mathf.Lerp(0f, 26f, Mathf.InverseLerp(55f, 10f, kameraPitch));
        if (kameraKick > 0f)
            cam.transform.position += Vector3.up * kameraKick * 0.35f
                + new Vector3(Mathf.Sin(Time.time * 47f), 0, Mathf.Cos(Time.time * 39f)) * kameraKick * 0.22f;
        cam.transform.LookAt(blick);
    }

    void SchulterKameraFolgen(bool sofort = false)
    {
        // Schulterkamera: hinter/ueber Lemars rechter Schulter, Maus-Yaw/Pitch,
        // Kollision gegen Gebäude (Kamera rueckt vor statt durch Waende).
        float yawRad = schulterYaw * Mathf.Deg2Rad;
        float pitchRad = schulterPitch * Mathf.Deg2Rad;
        Vector3 vor = new Vector3(Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
            Mathf.Sin(pitchRad), Mathf.Cos(yawRad) * Mathf.Cos(pitchRad));
        Vector3 rechts = new Vector3(Mathf.Cos(yawRad), 0, -Mathf.Sin(yawRad));
        Vector3 kopf = lemar.position + Vector3.up * 1.85f;
        Vector3 soll = kopf - vor * 5.6f + rechts * 1.15f + Vector3.up * 0.55f;
        // Kamera-Kollision: Strahl vom Kopf zur Soll-Position.
        Vector3 richtung = soll - kopf;
        float distanz = richtung.magnitude;
        if (Physics.SphereCast(kopf, 0.32f, richtung.normalized, out RaycastHit hit,
                distanz, ~0, QueryTriggerInteraction.Ignore))
            soll = kopf + richtung.normalized * Mathf.Max(0.6f, hit.distance - 0.25f);
        soll.y = Mathf.Max(soll.y, 0.7f);
        cam.transform.position = sofort ? soll
            : Vector3.Lerp(cam.transform.position, soll, 14f * Time.deltaTime);
        Vector3 blick = kopf + vor * 22f + rechts * 0.6f;
        if (kameraKick > 0f)
            cam.transform.position += Vector3.up * kameraKick * 0.18f;
        cam.transform.LookAt(blick);
        // Lemar dreht sich zur Blickrichtung, damit Schuss/Fadenkreuz stimmen.
        lemar.rotation = Quaternion.Euler(0, schulterYaw, 0);
    }

    // Nahbereich-Details für Schulterkamera: Eingänge, Vordächer, Schilder,
    // Straßenmobiliar, Boden-Markierungen, Pfützen-Reflexionen.
    void BaueNahDetails()
    {
        for (int i = 0; i < 130; i++)
        {
            float w = Zufall(0, Mathf.PI * 2f), r = Zufall(12f, 125f);
            var pos = new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r);
            float drehung = Zufall(0, 360f);
            int art = i % 5;
            if (art == 0)
            {
                // Eingang mit Vordach, Tuerlicht, Stufen.
                var tuer = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tuer.transform.position = pos + Vector3.up * 1.6f;
                tuer.transform.rotation = Quaternion.Euler(0, drehung, 0);
                tuer.transform.localScale = new Vector3(2.2f, 3.2f, 0.35f);
                tuer.GetComponent<Renderer>().material =
                    Mat(new Color(0.08f, 0.14f, 0.20f), 0.7f, 0.95f, 0.6f);
                var dach = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dach.transform.position = pos + Vector3.up * 3.5f;
                dach.transform.rotation = Quaternion.Euler(0, drehung, 0);
                dach.transform.localScale = new Vector3(3.6f, 0.22f, 1.8f);
                Destroy(dach.GetComponent<Collider>());
                dach.GetComponent<Renderer>().material = Mat(Neon(i), 1.4f, 0.6f, 0.4f);
                NeonSchild(pos + Vector3.up * 4.6f, drehung, Neon(i + 2), Zufall(3f, 6f));
            }
            else if (art == 1)
            {
                // Straßenmobiliar: Bank, Poller mit Neon-Ring, Mülleimer.
                var bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bank.transform.position = pos + Vector3.up * 0.55f;
                bank.transform.rotation = Quaternion.Euler(0, drehung, 0);
                bank.transform.localScale = new Vector3(2.6f, 0.25f, 0.8f);
                bank.GetComponent<Renderer>().material = metallMat;
                var ruecken = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ruecken.transform.position = pos + Vector3.up * 1.05f;
                ruecken.transform.rotation = Quaternion.Euler(0, drehung, 0);
                ruecken.transform.localScale = new Vector3(2.6f, 0.8f, 0.18f);
                Destroy(ruecken.GetComponent<Collider>());
                ruecken.GetComponent<Renderer>().material = metallMat;
                for (int k = 0; k < 3; k++)
                {
                    var poller = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    poller.transform.position = pos + new Vector3(k * 1.6f - 1.6f, 0.55f, 2.2f);
                    poller.transform.localScale = new Vector3(0.22f, 0.55f, 0.22f);
                    poller.GetComponent<Renderer>().material = Mat(Neon(i + k), 1.8f, 0.5f, 0.6f);
                }
            }
            else if (art == 2)
            {
                // Boden-Detail: Zebrastreifen-Streifen + Pfützen-Reflexion.
                for (int k = 0; k < 5; k++)
                {
                    var streifen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    streifen.transform.position = pos + new Vector3(0, 0.07f, k * 1.1f - 2.2f);
                    streifen.transform.rotation = Quaternion.Euler(90f, drehung, 0);
                    streifen.transform.localScale = new Vector3(4.5f, 0.65f, 1f);
                    Destroy(streifen.GetComponent<Collider>());
                    streifen.GetComponent<Renderer>().material =
                        TransparentMat(new Color(0.85f, 0.92f, 1f, 0.5f), weichTex);
                }
                var pfütze = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pfütze.transform.position = pos + new Vector3(3f, 0.06f, 0);
                pfütze.transform.rotation = Quaternion.Euler(90f, drehung, 0);
                pfütze.transform.localScale = new Vector3(7f, 5f, 1f);
                Destroy(pfütze.GetComponent<Collider>());
                var pc = Neon(i); pc.a = 0.28f;
                pfütze.GetComponent<Renderer>().material = TransparentMat(pc, weichTex);
            }
            else if (art == 3)
            {
                // Werbesäule / Holo-Panel mit Neon-Rahmen.
                var säule = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                säule.transform.position = pos + Vector3.up * 2.1f;
                säule.transform.localScale = new Vector3(0.85f, 2.1f, 0.85f);
                säule.GetComponent<Renderer>().material =
                    Mat(new Color(0.06f, 0.08f, 0.14f), 0.3f, 0.8f, 0.6f);
                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.transform.position = pos + Vector3.up * 2.6f;
                panel.transform.rotation = Quaternion.Euler(0, drehung, 0);
                panel.transform.localScale = new Vector3(1.5f, 2.4f, 0.12f);
                Destroy(panel.GetComponent<Collider>());
                panel.GetComponent<Renderer>().material = Mat(Neon(i), 2.6f, 0.3f, 0f);
            }
            else
            {
                // Container-Stapel mit Kantenlicht als Deckung/Nahdetail.
                for (int k = 0; k < 2; k++)
                {
                    var cont = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cont.transform.position = pos + Vector3.up * (1.25f + k * 2.5f);
                    cont.transform.rotation = Quaternion.Euler(0, drehung + k * 7f, 0);
                    cont.transform.localScale = new Vector3(6f, 2.5f, 2.6f);
                    cont.GetComponent<Renderer>().material =
                        Mat(Neon(i) * 0.28f, 0.18f, 0.75f, 0.65f);
                }
                deckungen.Add(pos);
            }
        }
    }

    void GebäudeAusblenden()
    {
        // Gebäude zwischen Kamera und Brüdern weich ausblenden statt Verdeckung.
        var nochVerdeckt = new HashSet<Renderer>();
        Vector3 mitte = (lemar.position + lian.position) * 0.5f + Vector3.up * 1.5f;
        Vector3 richtung = mitte - cam.transform.position;
        var treffer = Physics.RaycastAll(cam.transform.position, richtung.normalized,
            richtung.magnitude, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in treffer)
        {
            var r = h.collider.GetComponent<Renderer>();
            if (r != null && gebaeudeSet.Contains(r)) nochVerdeckt.Add(r);
        }
        foreach (var r in nochVerdeckt)
            if (!ausgeblendet.Contains(r))
            {
                ausgeblendet.Add(r);
                var m = new Material(r.material);
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000;
                var c = m.color; c.a = 0.16f; m.color = c;
                r.material = m;
            }
        var wieder = new List<Renderer>();
        foreach (var r in ausgeblendet) if (!nochVerdeckt.Contains(r)) wieder.Add(r);
        foreach (var r in wieder)
        {
            ausgeblendet.Remove(r);
            var m = new Material(r.material);
            m.SetFloat("_Mode", 0f); m.SetInt("_ZWrite", 1);
            m.DisableKeyword("_ALPHABLEND_ON"); m.renderQueue = -1;
            var c = m.color; c.a = 1f; m.color = c; r.material = m;
        }
    }

    void KollisionAufloesen(Transform wer, float radius)
    {
        // Gebäude-Kollision: Figur wird horizontal aus der Gebäude-Box geschoben,
        // Durchlaufen ist nicht mehr möglich. Gilt für Brüder, Gegner und NPCs.
        Vector3 pos = wer.position;
        foreach (var box in kollisionsBoxen)
        {
            if (pos.y > box.max.y + 0.5f) continue;
            float minX = box.min.x - radius, maxX = box.max.x + radius;
            float minZ = box.min.z - radius, maxZ = box.max.z + radius;
            if (pos.x <= minX || pos.x >= maxX || pos.z <= minZ || pos.z >= maxZ) continue;
            float links = pos.x - minX, rechts = maxX - pos.x;
            float hinten = pos.z - minZ, vorne = maxZ - pos.z;
            float kleinste = Mathf.Min(Mathf.Min(links, rechts), Mathf.Min(hinten, vorne));
            if (kleinste == links) pos.x = minX;
            else if (kleinste == rechts) pos.x = maxX;
            else if (kleinste == hinten) pos.z = minZ;
            else pos.z = maxZ;
        }
        wer.position = pos;
    }
    void Bewege(Transform wer, Vector2 achse)
    {
        if (achse.sqrMagnitude < 0.01f) return;
        float yawRad = kameraYaw * Mathf.Deg2Rad;
        Vector3 vor = new Vector3(Mathf.Sin(yawRad), 0, Mathf.Cos(yawRad));
        Vector3 rechts = new Vector3(vor.z, 0, -vor.x);
        Vector3 richtung = (rechts * achse.x + vor * achse.y).normalized;
        float t = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
            ? dashTempo : tempo) * tempoFaktor;
        if (dashBuffer > 0f && dashCooldown <= 0f && wer == lemar)
        { dashBuffer = 0f; dashCooldown = 1.1f; t = dashTempo * 1.7f;
          kameraKick = Mathf.Max(kameraKick, 0.22f); SpieleSfx(sfxDash); }
        wer.position += richtung * t * Time.deltaTime;
        float r = new Vector2(wer.position.x, wer.position.z).magnitude;
        if (r > WeltRadius)
        {
            var p = wer.position; p.x *= WeltRadius / r; p.z *= WeltRadius / r; wer.position = p;
        }
        KollisionAufloesen(wer, 0.75f);
        wer.rotation = Quaternion.Slerp(wer.rotation, Quaternion.LookRotation(richtung),
            12f * Time.deltaTime);
        wer.position = new Vector3(wer.position.x,
            1f + Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.10f, wer.position.z);
    }

    void BrüderSystem(float dt)
    {
        float abstand = Vector3.Distance(lemar.position, lian.position);
        if (abstand < 5f) vertrauen = Mathf.Min(100f, vertrauen + dt * 2f);
        else if (abstand > 24f) vertrauen = Mathf.Max(0f, vertrauen - dt * 1.5f);
        if (abstand < 4f && vertrauen > 70f)
        {
            lemarHp = Mathf.Min(120f, lemarHp + dt * 1.4f);
            lianHp = Mathf.Min(120f, lianHp + dt * 1.4f);
        }
    }


    void FraktionenKi(float dt)
    {
        Vector3 mitte = (lemar.position + lian.position) * 0.5f;
        for (int i = npcs.Count - 1; i >= 0; i--)
        {
            var n = npcs[i];
            if (n.t == null) continue;
            if (n.hp <= 0f)
            {
                if (n.fraktion == "Polizei") { rufPolizei -= 25f; hitze = Mathf.Clamp(hitze + 30f, 0, 100f); }
                else if (n.fraktion == "Gang") rufGang -= 20f;
                else { rufZivil -= 30f; hitze = Mathf.Clamp(hitze + 20f, 0, 100f); }
                ZeigeBanner(n.fraktion + " gefallen — Ruf verändert sich");
                Destroy(n.t.gameObject); npcs.RemoveAt(i); continue;
            }
            n.timer -= dt; n.angriffTimer -= dt;
            float distSpieler = Vector3.Distance(n.t.position, mitte);
            Vector3 ziel = n.ziel; float tempoNpc = 2.2f;
            if (n.fraktion == "Zivil" || n.fraktion == "Händler")
            {
                // Zeugen: Hitze/Schüsse in der Naehe -> fliehen, Hitze steigt.
                if (hitze > 45f && distSpieler < 26f)
                {
                    ziel = n.t.position + (n.t.position - mitte).normalized * 30f;
                    tempoNpc = 5.2f;
                    if (n.timer <= 0f) { hitze = Mathf.Clamp(hitze + 3f, 0, 100f); n.timer = 2.5f; }
                }
                else if (Vector3.Distance(n.t.position, n.ziel) < 2f || n.timer <= 0f)
                {
                    float w = Zufall(0, Mathf.PI*2f), r = Zufall(15f, 90f);
                    n.ziel = new Vector3(Mathf.Cos(w)*r, 1.05f, Mathf.Sin(w)*r);
                    n.timer = Zufall(4f, 9f); ziel = n.ziel;
                }
            }
            else
            {
                // Polizei/Gang: bei Hitze gegeneinander, sonst Patrouille.
                // Emergent: Spieler kann Fraktionen aufeinander hetzen.
                Npc feind = null; float bd = 1e9f;
                foreach (var o in npcs)
                {
                    if (o == n || o.t == null) continue;
                    bool gegnerFraktion = (n.fraktion == "Polizei" && o.fraktion == "Gang")
                        || (n.fraktion == "Gang" && o.fraktion == "Polizei");
                    if (!gegnerFraktion) continue;
                    float d = Vector3.Distance(n.t.position, o.t.position);
                    if (d < bd) { bd = d; feind = o; }
                }
                bool kampf = feind != null && (hitze > 35f || bd < 22f);
                if (kampf)
                {
                    ziel = feind.t.position; tempoNpc = 3.6f;
                    if (bd < 30f && n.angriffTimer <= 0f)
                    {
                        n.angriffTimer = Zufall(1.6f, 2.6f);
                        feind.hp -= Zufall(14f, 26f);
                        SchadensZahlZeigen(feind.t.position, 20f,
                            n.fraktion == "Polizei" ? new Color(0.5f,0.75f,1f) : new Color(1f,0.45f,0.85f));
                        if (bd < 45f && distSpieler < 60f)
                            ZeigeBanner(n.fraktion + " kämpft gegen " + feind.fraktion);
                    }
                    if (bd < 16f) ziel = n.t.position; // Distanz halten
                }
                else if (n.fraktion == "Polizei" && hitze > 65f && distSpieler < 55f)
                {
                    ziel = mitte; tempoNpc = 4.2f;
                    if (distSpieler < 26f && n.angriffTimer <= 0f)
                    {
                        n.angriffTimer = 2.8f;
                        SchadenBruder(Vector3.Distance(n.t.position, lemar.position)
                            < Vector3.Distance(n.t.position, lian.position) ? lemar : lian, 9f);
                        ZeigeBanner("Polizei greift ein — Hitze zu hoch");
                    }
                }
                else if (Vector3.Distance(n.t.position, n.ziel) < 2f || n.timer <= 0f)
                {
                    float w = Zufall(0, Mathf.PI*2f), r = Zufall(30f, 100f);
                    n.ziel = new Vector3(Mathf.Cos(w)*r, 1.1f, Mathf.Sin(w)*r);
                    n.timer = Zufall(5f, 10f); ziel = n.ziel;
                }
            }
            Vector3 richtung = ziel - n.t.position; richtung.y = 0;
            if (richtung.magnitude > 1.6f)
            {
                n.t.position += richtung.normalized * tempoNpc * dt;
                n.t.rotation = Quaternion.Slerp(n.t.rotation,
                    Quaternion.LookRotation(richtung), 5f * dt);
            }
            KollisionAufloesen(n.t, 0.7f);
            n.t.position = new Vector3(n.t.position.x, 1.05f, n.t.position.z);
        }
    }

    void Interaktionen(float dt)
    {
        // G: Ablenkung wirft Lärmköder, Gegner/Fraktionen schauen dorthin.
        if (Input.GetKeyDown(KeyCode.G) && ablenkCooldown <= 0f)
        {
            ablenkCooldown = 8f; ablenkTimer = 6f;
            Ray strahl = cam.ScreenPointToRay(Input.mousePosition);
            ablenkPunkt = strahl.GetPoint(55f); ablenkPunkt.y = 1f;
            foreach (var g in gegner) g.ziel = ablenkPunkt;
            ZeigeBanner("Ablenkung geworfen — Gegner schauen weg");
            SchadensZahlZeigen(ablenkPunkt, 0f, Color.yellow);
        }
        if (!Input.GetKeyDown(KeyCode.R)) return;
        Vector3 mitte = (lemar.position + lian.position) * 0.5f;
        // Missionen per Interaktion: bestechen / stehlen / befreien.
        foreach (var m in missionen)
        {
            if (m.erledigt) continue;
            if (m.typ == "Zielperson" && m.zielGegner != null && m.zielGegner.t != null
                && Vector3.Distance(mitte, m.zielGegner.t.position) < 9f)
            {
                if (credits >= 150)
                {
                    credits -= 150; rufGang += 12f;
                    var g = m.zielGegner;
                    hackZiele.RemoveAll(z => z.gegner == g);
                    gegner.Remove(g); Destroy(g.t.gameObject);
                    MissionAbschließen(m, "bestochen, kein Schuss");
                }
                else ZeigeBanner("Bestechen kostet 150 Credits — du hast " + credits);
                return;
            }
            if (m.zielObjekt != null && Vector3.Distance(mitte, m.zielObjekt.position) < 8f)
            {
                if (m.typ == "Gefangener") { rufZivil += 20f; vertrauen = Mathf.Min(100f, vertrauen + 8f); }
                MissionAbschließen(m, m.typ == "Daten" ? "gestohlen" : "befreit");
                Destroy(m.zielObjekt.gameObject); m.zielObjekt = null;
                return;
            }
        }
        // Händler: heilen/kaufen mit Ruf-Bonus.
        foreach (var n in npcs)
        {
            if (n.fraktion != "Händler" || n.t == null) continue;
            if (Vector3.Distance(mitte, n.t.position) < 8f)
            {
                int preis = rufZivil > 30f ? 35 : 55;
                if (credits >= preis)
                {
                    credits -= preis;
                    lemarHp = Mathf.Min(160f, lemarHp + 45f);
                    lianHp = Mathf.Min(160f, lianHp + 45f);
                    ZeigeBanner("Händler: Heilung + Vorrat für " + preis + " Credits");
                }
                else ZeigeBanner("Händler-Heilung kostet " + preis + " Credits");
                return;
            }
        }
    }

    void GegnerKi(float dt)
    {
        hitze = Mathf.Clamp(hitze - dt * 0.5f, 0f, 100f);
        for (int i = gegner.Count - 1; i >= 0; i--)
        {
            var g = gegner[i];
            if (g.t == null) continue;
            if (g.dotTimer > 0f)
            {
                g.dotTimer -= dt; SchadenGegner(g, g.dot * dt, false);
                if (g.hp <= 0f) continue;
            }
            if (g.telegraph <= 0f)
                g.mat.SetColor("_EmissionColor", g.basisFarbe * (g.elite ? 0.9f : 0.35f));
            g.hpBalken.localScale = new Vector3(1.44f * Mathf.Clamp01(g.hp / g.maxHp), 0.10f, 0.05f);
            g.hpBalken.LookAt(cam.transform);
            if (g.stun > 0f) { g.stun -= dt; continue; }
            Transform zielBruder = Vector3.Distance(g.t.position, lemar.position)
                < Vector3.Distance(g.t.position, lian.position) ? lemar : lian;
            float distanz = Vector3.Distance(g.t.position, zielBruder.position);
            float jagd = ablenkTimer > 0f ? 0f : 34f + hitze * 0.35f;
            g.angriffTimer -= dt; g.zustandTimer -= dt;
            // Telegraph: sichtbares Aufladen vor starkem Angriff, kein unfairer Schaden.
            if (g.telegraph > 0f)
            {
                g.telegraph -= dt;
                g.mat.SetColor("_EmissionColor", Color.Lerp(g.basisFarbe, Color.red,
                    0.5f + 0.5f * Mathf.Sin(Time.time * 22f)) * 2.2f);
                if (g.telegraph <= 0f)
                {
                    g.mat.SetColor("_EmissionColor", g.basisFarbe * (g.elite ? 0.9f : 0.35f));
                    if (g.art == "Netzläufer")
                    {
                        trace = Mathf.Min(100f, trace + 18f);
                        ram = Mathf.Max(0f, ram - 2f);
                        ZeigeBanner("GEGENHACK — Trace steigt, RAM gestört");
                    }
                    else if (g.art == "Cyberpsycho")
                    {
                        g.t.position = Vector3.MoveTowards(g.t.position, zielBruder.position, 11f);
                        if (Vector3.Distance(g.t.position, zielBruder.position) < 3.2f)
                            SchadenBruder(zielBruder, g.schaden);
                    }
                    else SchießeProjektil(g.t.position + Vector3.up * 0.4f,
                        (zielBruder.position - g.t.position).normalized, true);
                    g.angriffTimer = g.elite ? 2.6f : 3.6f;
                }
                continue;
            }
            Vector3 ziel;
            if (distanz < jagd)
            {
                // Flankieren/Deckung statt stumpf zulaufen.
                Vector3 zuBruder = (zielBruder.position - g.t.position).normalized;
                Vector3 seite = Vector3.Cross(Vector3.up, zuBruder) * (i % 2 == 0 ? 1f : -1f);
                float wunschDistanz = g.art == "Cyberpsycho" ? 5f : 17f;
                ziel = zielBruder.position - zuBruder * wunschDistanz + seite * 7f;
                if (g.hp < g.maxHp * 0.35f && deckungen.Count > 0 && g.zustandTimer <= 0f)
                {
                    Vector3 beste = deckungen[0]; float bd = 1e9f;
                    foreach (var d in deckungen)
                    {
                        float dd = Vector3.Distance(g.t.position, d);
                        if (dd < bd) { bd = dd; beste = d; }
                    }
                    ziel = beste; g.zustandTimer = 4f;
                }
                if (g.angriffTimer <= 0f && distanz < 42f && g.waffenStoerung <= 0f)
                {
                    g.telegraph = g.elite ? 0.85f : 1.15f;
                    continue;
                }
            }
            else
            {
                ziel = g.ziel;
                if (Vector3.Distance(g.t.position, g.ziel) < 2f)
                    g.ziel = g.t.position + new Vector3(Zufall(-35f, 35f), 0, Zufall(-35f, 35f));
            }
            g.waffenStoerung = Mathf.Max(0f, g.waffenStoerung - dt);
            Vector3 richtung = ziel - g.t.position; richtung.y = 0;
            if (richtung.magnitude > 1.4f)
            {
                g.t.position += richtung.normalized * g.tempo * dt;
                KollisionAufloesen(g.t, 0.8f);
                g.t.rotation = Quaternion.Slerp(g.t.rotation,
                    Quaternion.LookRotation(richtung), 6f * dt);
            }
            if (distanz < 2.4f && g.angriffTimer <= 0f)
            {
                SchadenBruder(zielBruder, g.schaden * 0.7f);
                g.angriffTimer = 1.6f;
            }
        }
        if (lemarHp <= 0f || lianHp <= 0f)
        {
            ZeigeBanner("EIN BRUDER LIEGT — Frostbund holt ihn zurück");
            lemarHp = Mathf.Max(lemarHp, 45f); lianHp = Mathf.Max(lianHp, 45f);
            vertrauen = Mathf.Max(0f, vertrauen - 10f);
        }
    }

    void SchadenBruder(Transform wer, float schaden)
    {
        SpieleSfx(sfxTreffer);
        if (wer == lemar) lemarHp -= schaden; else lianHp -= schaden;
    }

    void SchadenGegner(Gegner g, float schaden, bool belohnung = true)
    {
        g.hp -= schaden;
        if (schaden >= 5f && g.t != null)
        {
            SchadensZahlZeigen(g.t.position, schaden, new Color(1f, 0.85f, 0.35f));
            // Treffer-Flash + Rueckstoss + Hitstop: sofortiges Feedback.
            g.mat.SetColor("_EmissionColor", Color.white * 2.6f);
            Vector3 weg = g.t.position - (lemar.position + lian.position) * 0.5f; weg.y = 0;
            if (weg.magnitude > 0.1f) g.t.position += weg.normalized * Mathf.Min(1.1f, schaden / 55f);
            if (schaden >= 40f) hitstopTimer = Mathf.Max(hitstopTimer, 0.045f);
        }
        if (g.hp > 0f) return;
        bool boss = g.art.StartsWith("Boss");
        credits += boss ? 400 : g.elite ? 140 : 60;
        ZeigeBanner(boss ? "BOSS VEX BESIEGT — +400 Credits" : g.art + " ausgeschaltet");
        hackZiele.RemoveAll(z => z.gegner == g);
        if (gewaehltesZiel != null && gewaehltesZiel.gegner == g) gewaehltesZiel = null;
        Destroy(g.t.gameObject);
        gegner.Remove(g);
        rufGang -= 6f; hitze = Mathf.Clamp(hitze + 6f * hitzeFaktor, 0, 100f);
        foreach (var m in missionen)
            if (!m.erledigt && m.zielGegner == g) MissionAbschließen(m, "ausgeschaltet");
    }

    void Netzläufer(float dt)
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.F))
        {
            scanAktiv = !scanAktiv;
            scanPanel.SetActive(scanAktiv);
            if (scanAktiv) ZeigeBanner("SCAN — Ziel anklicken, dann 1-4 Quickhack");
        }
        if (scanAktiv && Input.GetMouseButtonDown(0))
        {
            Vector3 zielBild = schulterModus
                ? new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0)
                : Input.mousePosition;
            float beste = 1e9f; HackZiel bestes = null;
            foreach (var z in hackZiele)
            {
                if (z.t == null) continue;
                Vector3 p = cam.WorldToScreenPoint(z.t.position);
                if (p.z < 0) continue;
                float d = Vector2.Distance(new Vector2(p.x, p.y), zielBild);
                if (d < beste && d < 170f) { beste = d; bestes = z; }
            }
            if (bestes != null)
            {
                gewaehltesZiel = bestes;
                ZeigeBanner("Ziel erfasst: " + bestes.name);
            }
        }
        // Upload laeuft, Trace steigt, Gegenhack moeglich.
        foreach (var g in gegner)
        {
            if (g.hackIndex < 0) continue;
            g.upload += dt;
            trace = Mathf.Min(100f, trace + dt * (g.elite ? 7f : 4.5f) * traceFaktor);
            if (trace >= 100f)
            {
                trace = 55f; ram = 0f; g.hackIndex = -1;
                ZeigeBanner("TRACE VOLL — Upload abgebrochen, RAM leer");
                continue;
            }
            if (g.upload >= g.uploadDauer)
            {
                int h = g.hackIndex; g.hackIndex = -1;
                WendeHackAn(g, h);
            }
        }
        for (int i = 0; i < 4; i++)
        {
            if (!Input.GetKeyDown(KeyCode.Alpha1 + i)) continue;
            if (!scanAktiv || gewaehltesZiel == null)
            { ZeigeBanner("Erst Tab/F Scan und Ziel anklicken"); continue; }
            if (hackCooldown[i] > 0f) { ZeigeBanner(hackNamen[i] + " laedt noch"); continue; }
            if (ram < hackKosten[i]) { ZeigeBanner("Nicht genug RAM"); continue; }
            ram -= hackKosten[i]; hackCooldown[i] = 5f + i * 3f;
            hitze = Mathf.Clamp(hitze + 5f, 0f, 100f);
            if (gewaehltesZiel.gegner != null)
            {
                var g = gewaehltesZiel.gegner;
                g.hackIndex = i; g.upload = 0f;
                g.uploadDauer = 0.8f + i * 0.55f + (g.elite ? 0.7f : 0f);
                ZeigeBanner($"Upload {hackNamen[i]} -> {g.art} ..."); SpieleSfx(sfxHack);
            }
            else
            {
                string name = gewaehltesZiel.name;
                bool missionObjekt = false;
                foreach (var m in missionen)
                {
                    if (!m.erledigt && m.zielObjekt != null
                        && gewaehltesZiel.t == m.zielObjekt)
                    {
                        missionObjekt = true;
                        if (m.typ == "Gefangener") { rufZivil += 20f; vertrauen = Mathf.Min(100f, vertrauen + 8f); }
                        MissionAbschließen(m, "gehackt");
                        Destroy(m.zielObjekt.gameObject); m.zielObjekt = null;
                    }
                }
                if (!missionObjekt && name.Contains("Automat"))
                { credits += 90; ZeigeBanner("Automat gehackt — +90 Credits"); }
                else if (!missionObjekt && name.Contains("Tor"))
                { ZeigeBanner("Sicherheitstor geöffnet"); Destroy(gewaehltesZiel.t.gameObject); }
                else if (!missionObjekt)
                {
                    hitze = Mathf.Max(0f, hitze - 22f);
                    ZeigeBanner("Ueberwachungskamera übernommen — Hitze sinkt");
                    Destroy(gewaehltesZiel.t.gameObject);
                }
                hackZiele.Remove(gewaehltesZiel); gewaehltesZiel = null;
            }
        }
    }

    void WendeHackAn(Gegner g, int h)
    {
        if (h == 0) { g.stun = 4f; ZeigeBanner("Kurzschluss — " + g.art + " betäubt"); }
        else if (h == 1) { g.dot = 26f; g.dotTimer = 6f; ZeigeBanner("Überhitzung — " + g.art + " brennt"); }
        else if (h == 2) { g.waffenStoerung = 9f; ZeigeBanner("Waffenstörung — " + g.art + " kann nicht schießen"); }
        else
        {
            if (g.elite) { g.stun = 7f; SchadenGegner(g, 180f); ZeigeBanner("Systemreset — Elite schwer getroffen"); }
            else { SchadenGegner(g, 9999f); ZeigeBanner("Systemreset — Ziel abgeschaltet (Hack-Weg)"); }
        }
    }

    void SchießeProjektil(Vector3 start, Vector3 richtung, bool feind)
    {
        var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        p.transform.position = start; p.transform.localScale = Vector3.one * 0.28f;
        Destroy(p.GetComponent<Collider>());
        p.GetComponent<Renderer>().material = Mat(feind
            ? new Color(1f, 0.25f, 0.35f) : new Color(0.35f, 0.95f, 1f), 3.4f, 0.2f, 0f);
        var licht = p.AddComponent<Light>();
        licht.type = LightType.Point; licht.intensity = 0.8f; licht.range = 5f;
        licht.color = feind ? Color.red : Color.cyan;
        projektile.Add(p.transform); projektilRichtung.Add(richtung.normalized);
        projektilFeind.Add(feind);
    }

    void Schießen(float dt)
    {
        schussCooldown -= dt;
        if (scanAktiv) return;
        bool willSchießen = Input.GetMouseButton(0) || schussBuffer > 0f;
        if (!willSchießen || schussCooldown > 0f) return;
        schussBuffer = 0f;
        if (!schulterModus && UnityEngine.EventSystems.EventSystem.current != null
            && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;
        schussCooldown = items[itemIndex] == "Pulsgewehr" ? 0.17f : 0.65f; SpieleSfx(sfxSchuss);
        hitze = Mathf.Clamp(hitze + 2.2f * hitzeFaktor, 0f, 100f);
        kameraKick = Mathf.Max(kameraKick, items[itemIndex] == "Pulsgewehr" ? 0.16f : 0.34f);
        foreach (var n in npcs)
            if ((n.fraktion == "Zivil" || n.fraktion == "Händler") && n.t != null
                && Vector3.Distance(n.t.position, lemar.position) < 22f)
                hitze = Mathf.Clamp(hitze + 1.2f, 0f, 100f); // Zeugen hören Schüsse
        Ray strahl = schulterModus
            ? cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0))
            : cam.ScreenPointToRay(Input.mousePosition);
        Vector3 zielPunkt = strahl.GetPoint(90f);
        if (Physics.Raycast(strahl, out RaycastHit treffer, 160f)) zielPunkt = treffer.point;
        if (items[itemIndex] == "Medkit")
        {
            lemarHp = Mathf.Min(120f, lemarHp + 28f); lianHp = Mathf.Min(120f, lianHp + 28f);
            ZeigeBanner("Medkit — beide geheilt"); return;
        }
        Vector3 start = lemar.position + Vector3.up * 0.4f;
        SchießeProjektil(start, zielPunkt - start, false);
        if (items[itemIndex] == "Frostgranate" || items[itemIndex] == "EMP-Ladung")
            ZeigeBanner(items[itemIndex] + " geworfen"); SpieleSfx(sfxSchuss);
    }

    void Projektile(float dt)
    {
        for (int i = projektile.Count - 1; i >= 0; i--)
        {
            var p = projektile[i];
            if (p == null) { projektile.RemoveAt(i); projektilRichtung.RemoveAt(i); projektilFeind.RemoveAt(i); continue; }
            p.position += projektilRichtung[i] * 46f * dt;
            bool weg = p.position.magnitude > 260f || p.position.y < 0f;
            if (!weg && projektilFeind[i])
            {
                if (Vector3.Distance(p.position, lemar.position) < 1.4f)
                { SchadenBruder(lemar, 13f); weg = true; }
                else if (Vector3.Distance(p.position, lian.position) < 1.4f)
                { SchadenBruder(lian, 13f); weg = true; }
            }
            if (!weg && !projektilFeind[i])
            {
                for (int j = gegner.Count - 1; j >= 0; j--)
                {
                    if (Vector3.Distance(p.position, gegner[j].t.position) < 1.7f)
                    {
                        float schaden = (items[itemIndex] == "EMP-Ladung" ? 95f
                            : items[itemIndex] == "Frostgranate" ? 70f : 42f) * schadenFaktor;
                        if (items[itemIndex] == "Frostgranate") gegner[j].stun = 2.2f;
                        SchadenGegner(gegner[j], schaden);
                        weg = true; break;
                    }
                }
            }
            if (!weg && !projektilFeind[i])
            {
                foreach (var u in umwelt)
                {
                    if (!u.aktiv || u.t == null) continue;
                    if (Vector3.Distance(p.position, u.t.position) < 1.8f)
                    {
                        u.hp -= 45f * schadenFaktor; weg = true;
                        if (u.hp <= 0f && u.art == "Fass") ExplodiereFass(u);
                        else if (u.hp <= 0f) { Destroy(u.t.gameObject); u.aktiv = false;
                            ZeigeBanner(u.art + " zerstört"); }
                        break;
                    }
                }
            }
            if (!weg && !projektilFeind[i])
            {
                foreach (var n in npcs)
                {
                    if (n.t == null) continue;
                    if (Vector3.Distance(p.position, n.t.position) < 1.6f)
                    {
                        n.hp -= 42f * schadenFaktor; weg = true;
                        SchadensZahlZeigen(n.t.position, 42f, Color.white);
                        if (n.fraktion == "Zivil" || n.fraktion == "Händler")
                        { rufZivil -= 12f; hitze = Mathf.Clamp(hitze + 14f, 0, 100f);
                          ZeigeBanner("Zivilist getroffen — Ruf sinkt, Zeugen!"); }
                        break;
                    }
                }
            }
            if (weg)
            {
                Destroy(p.gameObject);
                projektile.RemoveAt(i); projektilRichtung.RemoveAt(i); projektilFeind.RemoveAt(i);
            }
        }
    }

    void HudPanel(Transform eltern, Vector2 pos, Vector2 groesse)
    {
        var go = new GameObject("HudPanel"); go.transform.SetParent(eltern, false);
        var bild = go.AddComponent<Image>();
        bild.color = new Color(0.015f, 0.04f, 0.09f, 0.72f); bild.raycastTarget = false;
        var rt = bild.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f,0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = groesse;
        var rand = new GameObject("Rand"); rand.transform.SetParent(go.transform, false);
        var rb = rand.AddComponent<Image>(); rb.color = new Color(0.15f,0.85f,1f,0.55f);
        rb.raycastTarget = false;
        var rrt = rb.rectTransform; rrt.anchorMin = new Vector2(0,1); rrt.anchorMax = new Vector2(1,1);
        rrt.offsetMin = new Vector2(0,-3); rrt.offsetMax = Vector2.zero;
    }
    string Jahreszeit()
    {
        string[] j = { "Winter", "Frühling", "Sommer", "Herbst" };
        return j[(ebene - 1) % 4];
    }
    AudioClip Ton(float freq, float dauer, float laut, bool rauschen = false, float freqEnde = 0f)
    {
        int rate = 44100; int n = (int)(rate * dauer);
        var clip = AudioClip.Create("sfx", n, 1, rate, false);
        var daten = new float[n]; var r = new System.Random((int)(freq*10));
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float f = freqEnde > 0 ? Mathf.Lerp(freq, freqEnde, i/(float)n) : freq;
            float huelle = Mathf.Pow(1f - i/(float)n, 1.6f);
            daten[i] = (rauschen ? (float)(r.NextDouble()*2-1) : Mathf.Sin(2*Mathf.PI*f*t)) * huelle * laut;
        }
        clip.SetData(daten, 0); return clip;
    }
    void BaueAudio()
    {
        musikLaut = PlayerPrefs.GetFloat("MusikLaut", 0.8f);
        sfxLaut = PlayerPrefs.GetFloat("SfxLaut", 0.9f);
        var go = new GameObject("Audio");
        musikA = go.AddComponent<AudioSource>(); musikB = go.AddComponent<AudioSource>();
        sfxQuelle = go.AddComponent<AudioSource>();
        foreach (var q in new[]{musikA, musikB}) { q.loop = true; q.volume = 0f; q.spatialBlend = 0f; }
        sfxQuelle.spatialBlend = 0f;
        clipMenu = Resources.Load<AudioClip>("Musik/menu");
        clipSpiel = Resources.Load<AudioClip>("Musik/neonbasar");
        clipKampf = Resources.Load<AudioClip>("Musik/unterstadt");
        clipBoss = Resources.Load<AudioClip>("Musik/boss");
        if (clipSpiel == null) clipSpiel = Resources.Load<AudioClip>("Musik/frosthafen");
        sfxSchuss = Resources.Load<AudioClip>("Sfx/schuss") ?? Ton(880f, 0.16f, 0.5f, false, 180f);
        sfxTreffer = Resources.Load<AudioClip>("Sfx/treffer");
        sfxDash = Resources.Load<AudioClip>("Sfx/dash");
        sfxHack = Resources.Load<AudioClip>("Sfx/hack");
        sfxKlick = Resources.Load<AudioClip>("Sfx/klick");
        sfxHover = Resources.Load<AudioClip>("Sfx/hover");
        sfxExplosion = Resources.Load<AudioClip>("Sfx/explosion");
        sfxMission = Resources.Load<AudioClip>("Sfx/mission");
        MusikWechseln("menu", clipMenu, true);
    }
    void SpieleSfx(AudioClip clip)
    {
        if (clip != null && sfxQuelle != null) sfxQuelle.PlayOneShot(clip, sfxLaut);
    }
    void MusikWechseln(string ziel, AudioClip clip, bool sofort = false)
    {
        if (clip == null || musikZiel == ziel) return;
        musikZiel = ziel;
        var neuQ = musikAktivA ? musikB : musikA;
        neuQ.clip = clip; neuQ.volume = sofort ? musikLaut * 0.75f : 0f; neuQ.Play();
        musikAktivA = !musikAktivA; musikFade = sofort ? 0f : 1f;
        if (sofort) { var alt = musikAktivA ? musikB : musikA; alt.Stop(); alt.volume = 0f; }
    }
    void AudioUndEreignisse(float dt)
    {
        bool bossNah = false;
        foreach (var g in gegner) if (g.art.StartsWith("Boss") && g.t != null &&
            Vector3.Distance(g.t.position, lemar.position) < 55f) bossNah = true;
        if (!gestartet || pausiert) MusikWechseln("menu", clipMenu);
        else if (bossNah) MusikWechseln("boss", clipBoss);
        else if (hitze > 45f || gegner.Count > 0 && trace > 25f) MusikWechseln("kampf", clipKampf);
        else MusikWechseln("spiel", clipSpiel);
        if (musikFade > 0f)
        {
            musikFade = Mathf.Max(0f, musikFade - dt / 2.2f);
            var aktiv = musikAktivA ? musikA : musikB;
            var alt = musikAktivA ? musikB : musikA;
            aktiv.volume = (1f - musikFade) * musikLaut * 0.75f;
            alt.volume = musikFade * musikLaut * 0.75f;
            if (musikFade <= 0f) alt.Stop();
        }
        else
        {
            var aktiv = musikAktivA ? musikA : musikB;
            if (aktiv != null) aktiv.volume = musikLaut * 0.75f;
        }
        polizeiSterne = Mathf.Clamp(Mathf.CeilToInt(hitze / 100f * 6f), 0, 6);
        funkTimer -= dt; direktorTimer -= dt;
        if (funkTimer <= 0f && gestartet && !pausiert)
        {
            funkTimer = Zufall(24f, 42f);
            string[] funk = {
                "POLIZEIFUNK: Zwei Brüder im Neustadt-Sektor gesichtet.",
                "POLIZEIFUNK: Zeugen melden Neon-Aktivität, Streifen unterwegs.",
                "POLIZEIFUNK: Festung meldet erhöhte Bereitschaft.",
                "STADTFUNK: Marktstände öffnen, Händler zahlen gut für Ruhe." };
            NewsMelden(funk[rng.Next(funk.Length)]);
        }
        if (direktorTimer <= 0f && gestartet && !pausiert)
        {
            direktorTimer = Zufall(55f, 85f);
            string[] ereignisse = {
                "STADT-DIREKTOR: Gang besetzt ein Viertel — Vorsicht an den Marktständen.",
                "STADT-DIREKTOR: Ein Händler bietet Hilfe an, wenn der Ruf stimmt.",
                "STADT-DIREKTOR: Drohnenpatrouille über der Avenue.",
                "STADT-DIREKTOR: Stiller Moment — der Frost glitzert, Fähigkeiten laden." };
            NewsMelden(ereignisse[rng.Next(ereignisse.Length)]);
            ram = Mathf.Min(ramMax, ram + 2f);
        }
    }
    void BaueGeschaefteUndFestung()
    {
        // Geschäftszeile nahe Start: Schaufenster, Markisen, Neon-Schrift, Gehweg.
        string[] laeden = { "RAMEN", "BAR NEON", "WERKSTATT", "HOTEL FROST", "MARKT", "CLUB 24H" };
        for (int i = 0; i < laeden.Length; i++)
        {
            float x = -32f + i * 13f;
            var pos = new Vector3(x, 0, -26f);
            var haus = GameObject.CreatePrimitive(PrimitiveType.Cube);
            haus.transform.position = pos + Vector3.up * 5f;
            haus.transform.localScale = new Vector3(11f, 10f, 8f);
            haus.GetComponent<Renderer>().material = fassadenMat;
            kollisionsBoxen.Add(haus.GetComponent<Renderer>().bounds);
            var fenster = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fenster.transform.position = pos + new Vector3(0, 1.9f, 4.15f);
            fenster.transform.localScale = new Vector3(8.5f, 3.4f, 0.18f);
            Destroy(fenster.GetComponent<Collider>());
            fenster.GetComponent<Renderer>().material =
                Mat(new Color(1f,0.78f,0.45f), 1.5f, 0.95f, 0.2f);
            var markise = GameObject.CreatePrimitive(PrimitiveType.Cube);
            markise.transform.position = pos + new Vector3(0, 3.9f, 5.1f);
            markise.transform.rotation = Quaternion.Euler(18f, 0, 0);
            markise.transform.localScale = new Vector3(9.5f, 0.18f, 2.4f);
            Destroy(markise.GetComponent<Collider>());
            markise.GetComponent<Renderer>().material = Mat(Neon(i), 0.9f, 0.6f, 0.2f);
            NeonSchild(pos + new Vector3(0, 5.4f, 4.3f), 0f, Neon(i+1), 7f);
            var gehweg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gehweg.transform.position = pos + new Vector3(0, 0.14f, 7.2f);
            gehweg.transform.localScale = new Vector3(12.5f, 0.28f, 5.5f);
            Destroy(gehweg.GetComponent<Collider>());
            gehweg.GetComponent<Renderer>().material = Mat(new Color(0.20f,0.24f,0.32f), 0f, 0.7f, 0.3f);
            Laterne(pos + new Vector3(-5f, 0, 8.5f), Neon(i+2));
        }
        for (int i = 0; i < 14; i++)
        {
            float w = i / 14f * Mathf.PI * 2f;
            Laterne(new Vector3(Mathf.Cos(w)*Zufall(10f,30f), 0, Mathf.Sin(w)*Zufall(10f,30f)), Neon(i));
        }
        // Straßenmarkierungen + Pfützen auf der Hauptavenue.
        for (int i = -8; i <= 8; i++)
        {
            var strich = GameObject.CreatePrimitive(PrimitiveType.Quad);
            strich.transform.position = new Vector3(i * 7f, 0.08f, -13f);
            strich.transform.rotation = Quaternion.Euler(90f, 0, 0);
            strich.transform.localScale = new Vector3(3.6f, 0.45f, 1f);
            Destroy(strich.GetComponent<Collider>());
            strich.GetComponent<Renderer>().material =
                TransparentMat(new Color(0.95f,0.85f,0.45f,0.75f), weichTex);
            var pf = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pf.transform.position = new Vector3(i * 9f + 3f, 0.07f, Zufall(-18f, 14f));
            pf.transform.rotation = Quaternion.Euler(90f, Zufall(0,360f), 0);
            pf.transform.localScale = new Vector3(Zufall(5f,9f), Zufall(3f,6f), 1f);
            Destroy(pf.GetComponent<Collider>());
            var pc = Neon(i); pc.a = 0.30f;
            pf.GetComponent<Renderer>().material = TransparentMat(pc, weichTex);
        }
        // Festung als Landmarke mit Mauern, Türmen, Suchlicht.
        var fpos = new Vector3(72f, 0, 64f);
        for (int i = 0; i < 4; i++)
        {
            float w = i * Mathf.PI / 2f;
            var mauer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mauer.transform.position = fpos + new Vector3(Mathf.Cos(w)*20f, 5f, Mathf.Sin(w)*20f);
            mauer.transform.rotation = Quaternion.Euler(0, -w*Mathf.Rad2Deg, 0);
            mauer.transform.localScale = new Vector3(2.5f, 10f, 42f);
            mauer.GetComponent<Renderer>().material = Mat(new Color(0.10f,0.13f,0.22f), 0.25f, 0.7f, 0.6f);
            kollisionsBoxen.Add(mauer.GetComponent<Renderer>().bounds);
            var turm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            turm.transform.position = fpos + new Vector3(Mathf.Cos(w+0.78f)*28f, 11f, Mathf.Sin(w+0.78f)*28f);
            turm.transform.localScale = new Vector3(5f, 11f, 5f);
            turm.GetComponent<Renderer>().material = fassadenMat;
            NeonSchild(turm.transform.position + Vector3.up*8f, Zufall(0,360f), new Color(1f,0.25f,0.35f), 5f);
        }
        NeonSchild(fpos + Vector3.up*14f, 35f, new Color(1f,0.3f,0.4f), 12f);
        deckungen.Add(fpos);
    }
}
