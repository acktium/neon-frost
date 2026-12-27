using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Level 1 handdesignt: keine Zufallswelt. Straßenkreuz, Viertel, Plätze,
/// begehbare Orte, exakte Hitboxen, realistische Maßstäbe (1 Einheit = 1 m).
public partial class NeonFrostBootstrap
{
    Text newsText; float newsOffset; readonly Queue<string> newsQueue = new Queue<string>();
    float nahkampfCooldown, nahkampfAnim;
    Transform ausgangTor; bool ausgangOffen;

    GameObject Box(string name, Vector3 pos, Vector3 groesse, Material mat,
        float drehung = 0f, bool hitbox = true, bool deckung = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, drehung, 0);
        go.transform.localScale = groesse;
        go.GetComponent<Renderer>().material = mat;
        if (!hitbox) Destroy(go.GetComponent<Collider>());
        else kollisionsBoxen.Add(new Bounds(pos,
            drehung == 0f ? groesse : new Vector3(
                Mathf.Abs(Mathf.Cos(drehung * Mathf.Deg2Rad)) * groesse.x + Mathf.Abs(Mathf.Sin(drehung * Mathf.Deg2Rad)) * groesse.z,
                groesse.y,
                Mathf.Abs(Mathf.Sin(drehung * Mathf.Deg2Rad)) * groesse.x + Mathf.Abs(Mathf.Cos(drehung * Mathf.Deg2Rad)) * groesse.z)));
        if (deckung) deckungen.Add(pos);
        return go;
    }

    void Strasse(Vector3 von, Vector3 bis, float breite, string name)
    {
        Vector3 mitte = (von + bis) * 0.5f; Vector3 richtung = bis - von;
        float laenge = richtung.magnitude; float drehung = Mathf.Atan2(richtung.x, richtung.z) * Mathf.Rad2Deg;
        var s = Box(name, mitte + Vector3.up * 0.03f, new Vector3(breite, 0.06f, laenge),
            Mat(new Color(0.07f, 0.09f, 0.15f), 0.04f, 0.97f, 0.55f), drehung, false);
        s.GetComponent<Renderer>().material.mainTexture = asphaltTex;
        s.GetComponent<Renderer>().material.mainTextureScale = new Vector2(breite / 4f, laenge / 4f);
        // Gehwege beidseitig, 3 m breit, leicht erhöht.
        Vector3 seite = new Vector3(richtung.z, 0, -richtung.x).normalized;
        foreach (float vz in new[] { -1f, 1f })
            Box("Gehweg", mitte + seite * vz * (breite / 2f + 1.5f) + Vector3.up * 0.09f,
                new Vector3(3f, 0.18f, laenge), Mat(new Color(0.16f, 0.19f, 0.27f), 0.03f, 0.8f, 0.3f), drehung, false);
        // Mittelstreifen gestrichelt, Zebrastreifen an Enden.
        int striche = Mathf.FloorToInt(laenge / 6f);
        for (int i = 0; i < striche; i++)
        {
            Vector3 p = Vector3.Lerp(von, bis, (i + 0.5f) / striche);
            Box("Mittelstreifen", p + Vector3.up * 0.08f, new Vector3(0.28f, 0.03f, 3f),
                Mat(new Color(0.95f, 0.85f, 0.45f), 0.55f, 0.6f, 0f), drehung, false);
        }
        // Laternen alle 24 m versetzt, Pfützen mit Neon-Reflexion.
        int lampen = Mathf.FloorToInt(laenge / 24f);
        for (int i = 0; i <= lampen; i++)
        {
            Vector3 p = Vector3.Lerp(von, bis, lampen == 0 ? 0.5f : (float)i / lampen);
            Laterne(p + seite * (i % 2 == 0 ? 1 : -1) * (breite / 2f + 2.2f), Neon(i + (int)mitte.x));
            if (i % 2 == 0)
            {
                var pf = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pf.transform.position = p + seite * (i % 4 == 0 ? 2.5f : -2.5f) + Vector3.up * 0.07f;
                pf.transform.rotation = Quaternion.Euler(90f, drehung, 0);
                pf.transform.localScale = new Vector3(5f, 8f, 1f);
                Destroy(pf.GetComponent<Collider>());
                var pc = Neon(i + 2); pc.a = 0.32f;
                pf.GetComponent<Renderer>().material = TransparentMat(pc, weichTex);
            }
        }
    }

    // Wohnhaus/Block: exakte Box, Pixel-Fassade, dunkles Dach, Eingang, Schild.
    void Haus(Vector3 pos, float breite, float tiefe, float hoehe, int farbIndex, string schild = "")
    {
        var mat = new Material(fassadenMat);
        mat.color = new Color[] { new Color(0.82f,0.86f,1f), new Color(1f,0.88f,0.78f),
            new Color(0.78f,1f,0.92f), new Color(0.95f,0.82f,1f) }[Mathf.Abs(farbIndex) % 4];
        var haus = Box("Haus", pos + Vector3.up * hoehe / 2f, new Vector3(breite, hoehe, tiefe), mat);
        haus.GetComponent<Renderer>().material.mainTextureScale = new Vector2(breite / 24f, hoehe / 24f);
        gebaeude.Add(haus.GetComponent<Renderer>()); gebaeudeSet.Add(haus.GetComponent<Renderer>());
        // Dach: dunkel, leicht überstehend, dezente Neon-Kante nur vorne.
        Box("Dach", pos + Vector3.up * (hoehe + 0.25f), new Vector3(breite + 0.6f, 0.5f, tiefe + 0.6f),
            Mat(new Color(0.05f, 0.06f, 0.11f), 0.05f, 0.85f, 0.4f), 0f, false);
        Box("NeonKante", pos + new Vector3(0, hoehe - 0.15f, -tiefe / 2f - 0.08f),
            new Vector3(breite * 0.9f, 0.14f, 0.14f), Mat(Neon(farbIndex), 2.2f, 0.3f, 0f), 0f, false);
        // Eingang 2,2 m hoch, Vordach, Stufe.
        Box("Eingang", pos + new Vector3(0, 1.1f, -tiefe / 2f - 0.06f), new Vector3(1.6f, 2.2f, 0.12f),
            Mat(new Color(0.03f, 0.05f, 0.09f), 0.25f, 0.9f, 0.5f), 0f, false);
        Box("Vordach", pos + new Vector3(0, 2.45f, -tiefe / 2f - 0.8f), new Vector3(3.2f, 0.16f, 1.7f),
            Mat(Neon(farbIndex) * 0.5f, 0.8f, 0.7f, 0.4f), 0f, false);
        if (schild.Length > 0) NeonSchild(pos + new Vector3(0, 3.6f, -tiefe / 2f - 0.35f), 180f, Neon(farbIndex), Mathf.Min(breite * 0.8f, 10f));
        // Dachaufbau + Antenne mit Blinklicht.
        Box("Dachaufbau", pos + new Vector3(breite * 0.22f, hoehe + 1f, tiefe * 0.18f),
            new Vector3(3.5f, 1.6f, 3f), metallMat, 0f, false);
        var ant = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ant.transform.position = pos + new Vector3(-breite * 0.3f, hoehe + 3.5f, -tiefe * 0.25f);
        ant.transform.localScale = new Vector3(0.09f, 3.5f, 0.09f);
        Destroy(ant.GetComponent<Collider>()); ant.GetComponent<Renderer>().material = metallMat;
    }

    // Begehbares Gebäude: Wände mit Türlücke, Boden, Dach (fadebar), Einrichtung.
    void Begehbar(Vector3 pos, float breite, float tiefe, float hoehe, string name, int farbIndex, string einrichtung)
    {
        var wandMat = new Material(fassadenMat); wandMat.color = new Color(0.9f, 0.92f, 1f);
        float w = 0.45f; // Wandstärke
        Box(name + " Boden", pos + Vector3.up * 0.08f, new Vector3(breite, 0.16f, tiefe),
            Mat(new Color(0.20f, 0.17f, 0.24f), 0.10f, 0.9f, 0.4f), 0f, false);
        // Rückwand + Seitenwände komplett, Frontwand mit 2,4 m Türlücke in der Mitte.
        Box(name + " Wand", pos + new Vector3(0, hoehe / 2f, tiefe / 2f), new Vector3(breite, hoehe, w), wandMat);
        Box(name + " Wand", pos + new Vector3(-breite / 2f, hoehe / 2f, 0), new Vector3(w, hoehe, tiefe), wandMat);
        Box(name + " Wand", pos + new Vector3(breite / 2f, hoehe / 2f, 0), new Vector3(w, hoehe, tiefe), wandMat);
        float seiteBreite = (breite - 2.4f) / 2f;
        Box(name + " Wand", pos + new Vector3(-(1.2f + seiteBreite / 2f), hoehe / 2f, -tiefe / 2f),
            new Vector3(seiteBreite, hoehe, w), wandMat);
        Box(name + " Wand", pos + new Vector3(1.2f + seiteBreite / 2f, hoehe / 2f, -tiefe / 2f),
            new Vector3(seiteBreite, hoehe, w), wandMat);
        Box(name + " Sturz", pos + new Vector3(0, hoehe - (hoehe - 2.6f) / 2f, -tiefe / 2f),
            new Vector3(2.4f, hoehe - 2.6f, w), wandMat);
        var dach = Box(name + " Dach", pos + Vector3.up * (hoehe + 0.25f),
            new Vector3(breite + 0.8f, 0.5f, tiefe + 0.8f),
            Mat(new Color(0.06f, 0.07f, 0.13f), 0.08f, 0.85f, 0.4f), 0f, false);
        gebaeude.Add(dach.GetComponent<Renderer>()); gebaeudeSet.Add(dach.GetComponent<Renderer>());
        NeonSchild(pos + new Vector3(0, hoehe - 0.8f, -tiefe / 2f - 0.4f), 180f, Neon(farbIndex), Mathf.Min(breite * 0.85f, 14f));
        var schildGo = new GameObject(name + " Schrift");
        schildGo.transform.position = pos + new Vector3(0, hoehe + 1.6f, -tiefe / 2f);
        schildGo.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var tm = schildGo.AddComponent<TextMesh>();
        tm.text = name.ToUpper(); tm.fontSize = 96; tm.characterSize = 0.16f;
        tm.anchor = TextAnchor.MiddleCenter; tm.color = Neon(farbIndex); tm.fontStyle = FontStyle.Bold;
        // Innenlicht warm.
        var lichtGo = new GameObject(name + " Licht");
        lichtGo.transform.position = pos + Vector3.up * (hoehe - 0.6f);
        var pl = lichtGo.AddComponent<Light>(); pl.type = LightType.Point;
        pl.color = new Color(1f, 0.82f, 0.58f); pl.intensity = 1.5f; pl.range = Mathf.Max(breite, tiefe) * 1.1f;
        // Einrichtung mit Hitboxen je nach Art.
        if (einrichtung == "markt")
        {
            for (int i = 0; i < 6; i++)
            {
                float x = -breite / 2f + 3.5f + (i % 3) * (breite - 7f) / 2f;
                float z = i < 3 ? -tiefe / 4f : tiefe / 4f;
                Box("Marktstand", pos + new Vector3(x, 0.75f, z), new Vector3(3.6f, 1.5f, 1.8f),
                    Mat(Neon(i) * 0.45f, 0.5f, 0.7f, 0.3f), 0f, true, true);
                Box("Standdach", pos + new Vector3(x, 2.5f, z), new Vector3(4f, 0.14f, 2.4f),
                    Mat(Neon(i), 1.4f, 0.6f, 0f), 0f, false);
            }
        }
        else if (einrichtung == "klinik")
        {
            for (int i = 0; i < 4; i++)
                Box("Behandlungsbett", pos + new Vector3(-breite / 2f + 3f + i * 4.2f, 0.5f, tiefe / 4f),
                    new Vector3(1.1f, 0.9f, 2.3f), Mat(new Color(0.85f, 0.92f, 0.95f), 0.25f, 0.6f, 0.2f), 0f, true, true);
            Box("Empfang", pos + new Vector3(0, 0.65f, -tiefe / 4f), new Vector3(5f, 1.3f, 1.2f),
                Mat(new Color(0.15f, 0.45f, 0.55f), 0.6f, 0.7f, 0.4f), 0f, true, true);
        }
        else if (einrichtung == "bahnhof")
        {
            for (int i = 0; i < 5; i++)
                Box("Bank", pos + new Vector3(-8f + i * 4f, 0.45f, 0), new Vector3(2.6f, 0.8f, 0.8f),
                    Mat(new Color(0.35f, 0.22f, 0.14f), 0.1f, 0.7f, 0.2f), 0f, true, true);
            Box("Zug", pos + new Vector3(0, 2f, tiefe / 2f - 2.6f), new Vector3(breite - 3f, 3.6f, 3.2f),
                Mat(new Color(0.12f, 0.30f, 0.48f), 0.9f, 0.95f, 0.7f), 0f, true, true);
            Box("Anzeigetafel", pos + new Vector3(0, 3.8f, -tiefe / 2f + 1.2f), new Vector3(7f, 1.1f, 0.2f),
                Mat(new Color(0.1f, 0.9f, 1f), 2.4f, 0.3f, 0f), 0f, false);
        }
        else if (einrichtung == "festung")
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -breite / 2f + 3f + i * (breite - 6f) / 3f;
                Box("Knastzelle", pos + new Vector3(x, 1.6f, tiefe / 2f - 1.8f), new Vector3(3.4f, 3.2f, 0.25f),
                    Mat(new Color(0.45f, 0.5f, 0.6f), 0.3f, 0.9f, 0.8f), 0f, true, true);
            }
            Box("Verhörtisch", pos + new Vector3(0, 0.55f, 0), new Vector3(2.6f, 1.1f, 1.4f),
                Mat(new Color(0.25f, 0.25f, 0.32f), 0.3f, 0.8f, 0.6f), 0f, true, true);
            Box("Waffenschrank", pos + new Vector3(-breite / 2f + 1.4f, 1.2f, -tiefe / 4f), new Vector3(1.2f, 2.4f, 3.5f),
                Mat(new Color(0.18f, 0.28f, 0.22f), 0.5f, 0.8f, 0.6f), 0f, true, true);
        }
        else // laden
        {
            for (int i = 0; i < 4; i++)
                Box("Regal", pos + new Vector3(-breite / 2f + 2.6f + i * 3.4f, 1.1f, tiefe / 5f),
                    new Vector3(2.6f, 2.2f, 0.9f), Mat(Neon(i + 1) * 0.4f, 0.5f, 0.7f, 0.3f), 0f, true, true);
            Box("Kasse", pos + new Vector3(breite / 4f, 0.6f, -tiefe / 4f), new Vector3(3f, 1.2f, 1.1f),
                Mat(new Color(0.4f, 0.3f, 0.15f), 0.5f, 0.7f, 0.4f), 0f, true, true);
        }
        deckungen.Add(pos);
    }

    void BaueLevel1()
    {
        var boden = GameObject.CreatePrimitive(PrimitiveType.Plane);
        boden.name = "Stadtboden"; boden.transform.localScale = new Vector3(60, 1, 60);
        boden.GetComponent<Renderer>().material = bodenMat;
        // Handgesetztes Straßennetz: Hauptavenue N-S, Queravenue O-W, Ring, Gassen.
        Strasse(new Vector3(0, 0, -130), new Vector3(0, 0, 130), 14f, "Frostavenue");
        Strasse(new Vector3(-130, 0, 0), new Vector3(130, 0, 0), 14f, "Neonstraße");
        Strasse(new Vector3(-72, 0, -130), new Vector3(-72, 0, 130), 10f, "Hafenstraße");
        Strasse(new Vector3(72, 0, -130), new Vector3(72, 0, 130), 10f, "Klinikstraße");
        Strasse(new Vector3(-130, 0, -72), new Vector3(130, 0, -72), 10f, "Bahnhofstraße");
        Strasse(new Vector3(-130, 0, 72), new Vector3(130, 0, 72), 10f, "Festungsstraße");
        Strasse(new Vector3(-36, 0, -72), new Vector3(-36, 0, 72), 7f, "Marktgasse");
        Strasse(new Vector3(36, 0, -72), new Vector3(36, 0, 72), 7f, "Altstadtgasse");
        // Zentraler Platz mit Schiefem Baum, Brunnen, Bänken.
        Box("Neonplatz", new Vector3(0, 0.07f, 36), new Vector3(30f, 0.14f, 26f),
            Mat(new Color(0.14f, 0.16f, 0.26f), 0.25f, 0.95f, 0.5f), 0f, false);
        var brunnen = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        brunnen.transform.position = new Vector3(0, 0.7f, 36); brunnen.transform.localScale = new Vector3(7f, 0.7f, 7f);
        brunnen.GetComponent<Renderer>().material = Mat(new Color(0.15f, 0.55f, 0.75f), 1.2f, 0.98f, 0.6f);
        kollisionsBoxen.Add(new Bounds(new Vector3(0, 0.7f, 36), new Vector3(7f, 1.4f, 7f)));
        deckungen.Add(new Vector3(0, 0, 36));
        BaueSchieferBaum(new Vector3(-11, 0, 30));
        for (int i = 0; i < 6; i++)
        {
            float w = i / 6f * Mathf.PI * 2f;
            Box("Platzbank", new Vector3(Mathf.Cos(w) * 9f, 0.45f, 36 + Mathf.Sin(w) * 9f),
                new Vector3(2.6f, 0.8f, 0.8f), Mat(new Color(0.35f, 0.22f, 0.14f), 0.15f, 0.7f, 0.2f),
                -w * Mathf.Rad2Deg, true, true);
        }
        // Begehbare Orte an festen Plätzen.
        Begehbar(new Vector3(-54, 0, 36), 26f, 18f, 7f, "Neonmarkt", 1, "markt");
        Begehbar(new Vector3(54, 0, 36), 24f, 18f, 9f, "Frostklinik", 0, "klinik");
        Begehbar(new Vector3(-54, 0, -52), 30f, 20f, 10f, "Bahnhof Frost", 3, "bahnhof");
        Begehbar(new Vector3(54, 0, -52), 26f, 20f, 11f, "Polizeifestung", 4, "festung");
        Begehbar(new Vector3(20, 0, -20), 16f, 13f, 6f, "Ramen 24H", 2, "laden");
        Begehbar(new Vector3(-20, 0, 20), 16f, 13f, 6f, "Werkstatt", 3, "laden");
        // Handgesetzte Wohnblöcke: feste Positionen/Höhen je Viertel, hohe Türme außen.
        float[,] haeuser = {
            // x, z, breite, tiefe, hoehe
            {-20,-20,16,14,24},{-54,12,18,14,18},{-20,52,16,14,30},{20,52,16,14,26},
            {54,12,18,14,20},{20,-52,16,14,34},{-20,-52,16,14,28},{-88,36,20,16,44},
            {88,36,20,16,48},{-88,-36,20,16,40},{88,-36,20,16,52},{-36,92,22,16,58},
            {36,92,22,16,64},{-36,-96,22,16,55},{36,-96,22,16,60},{-92,92,24,18,72},
            {92,92,24,18,78},{-92,-92,24,18,68},{92,-92,24,18,82},{0,104,26,18,88},
            {0,-112,26,18,92},{-112,0,18,24,70},{112,0,18,24,76},{-54,92,20,16,50},
            {54,92,20,16,54},{-54,-96,20,16,48},{54,-96,20,16,52},{-88,0,16,20,36},
            {88,0,16,20,38},{20,20,14,12,16},{-54,-20,16,14,22},{54,-20,16,14,24},
        };
        string[] schilder = { "HOTEL FROST", "BAR NEON", "CLUB 24H", "WERK", "CAFE", "MARKT" };
        for (int i = 0; i < haeuser.GetLength(0); i++)
            Haus(new Vector3(haeuser[i,0], 0, haeuser[i,1]), haeuser[i,2], haeuser[i,3], haeuser[i,4],
                i, i % 5 == 0 ? schilder[i / 5 % schilder.Length] : "");
        // Autos handgesetzt an Straßenrändern, realistische Größe 4,8 m lang.
        Vector3[] autos = { new Vector3(4.5f,0,-40), new Vector3(-4.5f,0,18), new Vector3(4.5f,0,58),
            new Vector3(-40,0,4.5f), new Vector3(30,0,-4.5f), new Vector3(67.5f,0,-30),
            new Vector3(-67.5f,0,44), new Vector3(48,0,67.5f), new Vector3(-24,0,-67.5f) };
        for (int i = 0; i < autos.Length; i++)
        {
            BaueAuto(autos[i], i % 3 == 0 ? 90f : 0f, Neon(i) * 0.4f);
            bool quer = i % 3 == 0;
            kollisionsBoxen.Add(new Bounds(autos[i] + Vector3.up * 0.8f,
                quer ? new Vector3(4.8f, 1.6f, 2f) : new Vector3(2f, 1.6f, 4.8f)));
        }
        // Container, Marktstände draußen, Fässer als Deckung mit Hitbox.
        for (int i = 0; i < 10; i++)
        {
            float x = -60f + i * 13f;
            Box("Container", new Vector3(x, 1.3f, -84f), new Vector3(6f, 2.6f, 2.5f),
                Mat(Neon(i) * 0.35f, 0.25f, 0.75f, 0.6f), i % 2 == 0 ? 0f : 8f, true, true);
        }
        // Ausgangstor nach Level 2 am Nordende der Frostavenue.
        Box("Ausgang Säule", new Vector3(-6, 4f, 118), new Vector3(1.6f, 8f, 1.6f), metallMat, 0f, true, true);
        Box("Ausgang Säule", new Vector3(6, 4f, 118), new Vector3(1.6f, 8f, 1.6f), metallMat, 0f, true, true);
        Box("Ausgang Bogen", new Vector3(0, 8.4f, 118), new Vector3(13.6f, 1.2f, 1.6f),
            Mat(new Color(0.2f, 1f, 0.65f), 2.6f, 0.4f, 0f), 0f, false);
        ausgangTor = Box("Ausgangstor", new Vector3(0, 3.5f, 118), new Vector3(10.4f, 7f, 0.4f),
            TransparentMat(new Color(0.2f, 1f, 0.65f, 0.35f), weichTex), 0f, false).transform;
        NeonSchild(new Vector3(0, 10.2f, 117f), 180f, new Color(0.2f, 1f, 0.65f), 12f);
        // Überwachungskameras an festen Ecken.
        Vector3[] kameras = { new Vector3(9,6,9), new Vector3(-9,6,-9), new Vector3(45,7,27), new Vector3(-45,7,-43) };
        foreach (var kp in kameras)
        {
            var k = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            k.name = "Überwachungskamera"; k.transform.position = kp; k.transform.localScale = Vector3.one * 0.7f;
            k.GetComponent<Renderer>().material = Mat(new Color(0.9f, 0.2f, 0.25f), 1.8f, 0.4f, 0.5f);
            hackZiele.Add(new HackZiel { t = k.transform, name = "Überwachungskamera",
                kameraObjekt = true, rend = k.GetComponent<Renderer>() });
        }
    }

    void BaueSchieferBaum(Vector3 pos)
    {
        var baum = new GameObject("Schiefer Baum"); baum.transform.position = pos;
        var stamm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stamm.transform.SetParent(baum.transform, false);
        stamm.transform.localPosition = new Vector3(0, 4f, 0);
        stamm.transform.localRotation = Quaternion.Euler(0, 0, 13f);
        stamm.transform.localScale = new Vector3(0.8f, 4f, 0.8f);
        stamm.GetComponent<Renderer>().material = Mat(new Color(0.12f, 0.08f, 0.07f), 0.1f, 0.6f, 0.1f);
        kollisionsBoxen.Add(new Bounds(pos + Vector3.up * 2f, new Vector3(1.6f, 4f, 1.6f)));
        Vector3[] kronen = { new Vector3(0,9,0), new Vector3(-2.6f,7.6f,1.2f), new Vector3(2.8f,8.2f,-1f),
            new Vector3(0.6f,10.6f,1.8f), new Vector3(-1.4f,9.8f,-2.2f) };
        foreach (var kp in kronen)
        {
            var krone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            krone.transform.SetParent(baum.transform, false);
            krone.transform.localPosition = kp; krone.transform.localScale = Vector3.one * 4.6f;
            Destroy(krone.GetComponent<Collider>());
            krone.GetComponent<Renderer>().material = Mat(new Color(0.10f, 0.38f, 0.34f), 0.55f, 0.5f, 0.1f);
        }
    }

    // News-Ticker unten: Meldungen scrollen durch, ersetzen nichts in der Mitte.
    void BaueNewsTicker(Transform canvas)
    {
        var panel = new GameObject("NewsTicker"); panel.transform.SetParent(canvas, false);
        var bild = panel.AddComponent<Image>(); bild.color = new Color(0.02f, 0.05f, 0.12f, 0.88f);
        var rt = bild.rectTransform; rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0);
        rt.offsetMin = new Vector2(0, 0); rt.offsetMax = new Vector2(0, 46);
        var label = NeuerText(panel.transform, "NEON NEWS", 24, new Vector2(-820, 0),
            TextAnchor.MiddleLeft, new Vector2(220, 46));
        label.color = new Color(0.2f, 0.95f, 1f); label.fontStyle = FontStyle.Bold;
        newsText = NeuerText(panel.transform, "", 24, new Vector2(120, 0),
            TextAnchor.MiddleLeft, new Vector2(1500, 46));
        newsText.color = new Color(0.92f, 0.96f, 1f);
        NewsMelden("Frost über der Neustadt — Straßen nass, Neon spiegelt sich");
        NewsMelden("Neonmarkt geöffnet, Händler zahlen gut für Ruhe");
        NewsMelden("Polizei erhöht Präsenz an der Frostavenue");
    }
    void NewsMelden(string text)
    {
        newsQueue.Enqueue("+++ " + text + "   ");
        if (newsQueue.Count > 8) newsQueue.Dequeue();
    }
    void NewsTickerUpdate(float dt)
    {
        if (newsText == null) return;
        string alle = string.Join("", newsQueue.ToArray());
        if (alle.Length == 0) return;
        newsOffset += dt * 7f;
        int start = Mathf.FloorToInt(newsOffset) % alle.Length;
        string rotiert = alle.Substring(start) + alle.Substring(0, start);
        newsText.text = rotiert.Length > 110 ? rotiert.Substring(0, 110) : rotiert;
    }

    // Nahkampf Rechtsklick: Bogen vor Lemar, Knockback, Sound, Hitstop.
    void Nahkampf(float dt)
    {
        nahkampfCooldown -= dt; nahkampfAnim -= dt;
        if (!Input.GetMouseButtonDown(1) || nahkampfCooldown > 0f || scanAktiv) return;
        nahkampfCooldown = 0.55f; nahkampfAnim = 0.28f;
        SpieleSfx(sfxTreffer); kameraKick = Mathf.Max(kameraKick, 0.20f);
        Vector3 vor = schulterModus
            ? new Vector3(Mathf.Sin(schulterYaw * Mathf.Deg2Rad), 0, Mathf.Cos(schulterYaw * Mathf.Deg2Rad))
            : lemar.forward;
        bool getroffen = false;
        for (int i = gegner.Count - 1; i >= 0; i--)
        {
            var g = gegner[i]; if (g.t == null) continue;
            Vector3 diff = g.t.position - lemar.position; diff.y = 0;
            if (diff.magnitude < 3.4f && Vector3.Dot(diff.normalized, vor) > 0.25f)
            {
                g.t.position += diff.normalized * 2.6f;
                KollisionAufloesen(g.t, 0.8f);
                SchadenGegner(g, 55f * schadenFaktor);
                getroffen = true;
            }
        }
        foreach (var u in umwelt)
        {
            if (!u.aktiv || u.t == null) continue;
            Vector3 diff = u.t.position - lemar.position; diff.y = 0;
            if (diff.magnitude < 3.2f && Vector3.Dot(diff.normalized, vor) > 0.2f)
            { u.hp -= 55f; if (u.hp <= 0f && u.art == "Fass") ExplodiereFass(u); getroffen = true; }
        }
        if (getroffen) { hitstopTimer = Mathf.Max(hitstopTimer, 0.05f); hitze = Mathf.Clamp(hitze + 1.5f, 0, 100f); }
        // Sichtbarer Schlag-Bogen.
        var bogen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bogen.transform.position = lemar.position + vor * 2f + Vector3.up * 0.6f;
        bogen.transform.LookAt(cam.transform);
        bogen.transform.localScale = new Vector3(3.2f, 1.6f, 1f);
        Destroy(bogen.GetComponent<Collider>());
        var bc = new Color(0.35f, 0.95f, 1f, 0.55f);
        bogen.GetComponent<Renderer>().material = TransparentMat(bc, weichTex);
        Destroy(bogen, 0.22f);
    }

    // Übergang Level 1 -> 2: Tor öffnet nach Missionen, Durchgehen startet Ebene 2.
    void AusgangUpdate(float dt)
    {
        if (ausgangTor == null) return;
        bool alleFertig = missionen.Count > 0;
        foreach (var m in missionen) if (!m.erledigt) alleFertig = false;
        if (alleFertig && !ausgangOffen)
        {
            ausgangOffen = true;
            ZeigeBanner("AUSGANG OFFEN — Nordtor der Frostavenue, Ebene 2 wartet");
            NewsMelden("Brüder haben die Neustadt geräumt — Nordtor offen");
            SpieleSfx(sfxMission);
        }
        ausgangTor.gameObject.SetActive(!ausgangOffen || Mathf.Sin(Time.time * 3f) > -0.4f);
        if (ausgangOffen && Vector3.Distance(lemar.position, new Vector3(0, lemar.position.y, 118)) < 4.5f)
        {
            ausgangOffen = false;
            lemar.position = new Vector3(-1.4f, 1f, -8f);
            lian.position = new Vector3(1.4f, 0.85f, -8f);
            NaechsteEbene();
            NewsMelden("Ebene " + ebene + " erreicht — neue Viertel, neue Gefahren");
        }
    }
}
