using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Audio;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Review
{
    /// <summary>
    /// Bedient das ganze Spiel ohne Verstand: alle Tasten in allen Menüs, Geräte verschwinden, das Fenster verliert den Fokus,
    /// Bilder dauern mal nichts und mal eine Sekunde, Speichern misslingt. Es darf nichts abstürzen und kein Bild ungültig sein.
    /// </summary>
    public sealed class RWildAppTests
    {
        private static readonly int Seeds = int.TryParse(Environment.GetEnvironmentVariable("NF_R_SEEDS"), out int seeds) ? seeds : 3;

        private const int Frames = 12000;
        private const int BlockFrames = 300;
        private const int MaxSprites = 6000;
        private const int MaxUi = 1500;

        [Test]
        public void NothingInAnyMenuOrFightBreaksTheApp()
        {
            var problems = new Dictionary<string, string>();
            var seenScreens = new SortedSet<string>();
            var seenPhases = new SortedSet<string>();
            // Kam eine Phase zufällig nicht vor, spielt es weiter, statt sich auf das Glück der Startzahlen zu verlassen.
            for (int seed = 1; seed <= Seeds || (seenPhases.Count < 5 && seed <= Seeds * 3); seed++)
            {
                Play((ulong)seed, problems, seenScreens, seenPhases);
            }

            TestContext.WriteLine("Bildschirme: " + string.Join(", ", seenScreens));
            TestContext.WriteLine("Phasen: " + string.Join(", ", seenPhases));
            Assert.That(problems.Values, Is.Empty, string.Join("\n", problems.Values));
            Assert.That(seenPhases, Has.Count.EqualTo(5), "Nicht jede Phase kam vor: " + string.Join(", ", seenPhases));
        }

        private static void Play(ulong seed, Dictionary<string, string> problems, ISet<string> seenScreens, ISet<string> seenPhases)
        {
            var rng = new Rng(seed, 41UL);

            // Eigener Zufall: Wie oft das Spiel speichert, soll nicht ändern, was danach gedrückt wird.
            var saves = new UnreliableStore(new Rng(seed, 42UL));
            var raw = new RawInput();
            GameApp app = Start(saves, rng);
            for (int frame = 1; frame <= Frames; frame++)
            {
                try
                {
                    Shuffle(raw, rng, isPlaying: frame / BlockFrames % 3 != 0);
                    Push(app.Session, rng);
                    app.Update(raw, DeltaOf(rng));
                    Check(app, problem => Add(problems, problem, "Startzahl " + seed + " Bild " + frame + ": " + problem));
                }
                catch (Exception broken)
                {
                    Add(problems, broken.StackTrace.Split('\n')[0],
                        "Startzahl " + seed + " Bild " + frame + " " + app.Screen + ": " + broken);
                    return;
                }

                seenScreens.Add(app.Screen == null ? "Spiel" : app.Screen.GetType().Name);
                seenPhases.Add(app.Session == null ? "ohne Lauf" : app.Session.Phase.ToString());
                if (app.QuitRequested || rng.Chance(0.0005f))
                {
                    app = Start(saves, rng);
                }
            }
        }

        private static GameApp Start(ISaveStore saves, Rng rng)
        {
            return new GameApp(TestContent.Real, saves, null, new StartOptions
            {
                Seed = (ulong)rng.RangeInt(1, 9999), StartFloor = rng.Chance(0.5f) ? 10 : rng.RangeInt(1, 11),
                KeyboardBrother = rng.RangeInt(0, 2)
            });
        }

        private static float DeltaOf(Rng rng)
        {
            int kind = rng.RangeInt(0, 20);
            return kind == 0 ? 0f : kind == 1 ? 1f : kind == 2 ? 0.0001f : rng.Range(0.004f, 0.04f);
        }

        // Ebenen enden hier schneller als im Spiel, damit Rast, Rückfall, Niederlage und Sieg oft genug vorkommen.
        private static void Push(GameSession session, Rng rng)
        {
            if (session == null || session.Phase != SessionPhase.Floor || session.Floor.Tick < 60)
            {
                return;
            }

            if (rng.Chance(0.005f) && session.Floor.Players.All(player => !player.IsDowned))
            {
                session.Floor.Outcome = FloorOutcome.Completed;
            }
            else if (rng.Chance(0.002f))
            {
                // Eine echte Niederlage braucht verbrauchte Chips und Rückfälle; so kommt sie sicher vor.
                session.Floor.Outcome = FloorOutcome.Defeat;
            }
            else if (rng.Chance(0.004f))
            {
                foreach (Player player in session.Floor.Players)
                {
                    player.InvulnerableLeft = 0f;
                    DamageService.Apply(session.Context, player, new HitRequest { Damage = 9999f, Side = SourceSide.World });
                }
            }
        }

        private static void Shuffle(RawInput raw, Rng rng, bool isPlaying)
        {
            foreach (GameKey key in (GameKey[])Enum.GetValues(typeof(GameKey)))
            {
                if (rng.Chance(0.05f))
                {
                    raw.Keys.Set(key, rng.Chance(0.2f));
                }
            }

            if (isPlaying)
            {
                // Sonst stünde das Spiel fast immer in der Pause und niemand spielte.
                raw.Keys.Set(GameKey.Escape, false);
                raw.Keys.Set(GameKey.P, false);
            }

            raw.Keys.Set(GameKey.Enter, rng.Chance(0.12f));
            raw.Focused = isPlaying || raw.Focused ? !rng.Chance(isPlaying ? 0.0002f : 0.004f) : rng.Chance(0.3f);
            raw.Mouse = rng.Chance(0.2f) ? (MouseButtons)rng.RangeInt(0, 8) : MouseButtons.None;
            raw.MouseLogical = new Vec2(rng.Range(-50f, 1330f), rng.Range(-50f, 770f));
            raw.Wheel = rng.Chance(0.1f) ? rng.RangeInt(-3, 4) : 0;
            for (int i = 0; i < RawInput.MaxPads; i++)
            {
                ref RawGamepad pad = ref raw.Pad(i);
                if (rng.Chance(isPlaying ? 0.0003f : 0.004f))
                {
                    pad.Connected = !pad.Connected;
                    pad.DeviceId = rng.Chance(0.5f) ? 10 + i : rng.RangeInt(10, 40);
                }

                pad.LeftStick = Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi)) * rng.Range(0f, 1.4f);
                pad.RightStick = rng.Chance(0.5f) ? Vec2.Zero : Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi));
                pad.RightTrigger = rng.Range(0f, 1f);
                pad.LeftTrigger = rng.Range(0f, 1f);
                PadButtons pressed = rng.Chance(0.25f) ? (PadButtons)(1 << rng.RangeInt(0, 14)) : PadButtons.None;
                pad.Buttons = isPlaying ? pressed & ~PadButtons.Start : pressed;
            }
        }

        private static void Check(GameApp app, Action<string> report)
        {
            FramePlan plan = app.Frame;
            if (plan.Ui.Count == 0 && plan.ViewCount == 0)
            {
                report("leeres Bild");
            }

            if (plan.Ui.Count > MaxUi)
            {
                report("zu viele Oberflächenteile " + plan.Ui.Count);
            }

            for (int i = 0; i < plan.ViewCount; i++)
            {
                CheckView(plan.View(i), app.Sprites, report);
            }

            foreach (UiItem item in plan.Ui)
            {
                if (!IsFine(item.Rect.X) || !IsFine(item.Rect.Y) || !IsFine(item.Rect.Width) || !IsFine(item.Rect.Height)
                    || !IsFine(item.Fill))
                {
                    report("ungültiges Oberflächenteil " + item.Kind + " " + item.Content);
                }

                if (item.Kind == UiKind.Text && (item.Content == null || item.Content.Contains("{") || item.Content.Contains("NaN")))
                {
                    report("ungültiger Text " + item.Content);
                }
            }

            foreach (SoundPlay sound in app.Audio.Sounds)
            {
                if (!IsFine(sound.Gain) || !IsFine(sound.Pan) || !IsFine(sound.Pitch) || !IsFine(sound.Muffle) || sound.Gain > 2f)
                {
                    report("ungültiger Klang " + sound.Sound);
                }
            }
        }

        private static void CheckView(ViewPlan view, SpriteCatalog sprites, Action<string> report)
        {
            if (!IsFine(view.Center.X) || !IsFine(view.Center.Y) || !IsFine(view.Zoom) || view.Zoom <= 0f || !IsFine(view.ShakeOffset.X))
            {
                report("ungültige Kamera");
            }

            if (view.Sprites.Count > MaxSprites)
            {
                report("zu viele Bilder " + view.Sprites.Count);
            }

            foreach (SpriteDraw sprite in view.Sprites)
            {
                if (!sprite.Sprite.Exists || sprite.Sprite.Index >= sprites.Count
                    || !IsFine(sprite.Position.X) || !IsFine(sprite.Position.Y)
                    || !IsFine(sprite.Size.X) || !IsFine(sprite.Size.Y) || !IsFine(sprite.Rotation) || !IsFine(sprite.Color.A))
                {
                    report("ungültiges Bild auf " + sprite.Layer);
                }
            }

            foreach (LightDraw light in view.Lights)
            {
                if (!IsFine(light.Position.X) || !IsFine(light.Radius) || light.Radius < 0f || !IsFine(light.Intensity))
                {
                    report("ungültiges Licht");
                }
            }
        }

        private static bool IsFine(float value)
        {
            return float.IsFinite(value);
        }

        private static void Add(Dictionary<string, string> problems, string text, string full)
        {
            string kind = new string(text.Where(sign => !char.IsDigit(sign)).ToArray());
            if (!problems.ContainsKey(kind))
            {
                problems.Add(kind, full);
            }
        }

        /// <summary>Hält Dateien im Speicher; manchmal misslingt das Schreiben, selten ist der Inhalt abgeschnitten.</summary>
        private sealed class UnreliableStore : ISaveStore
        {
            private readonly Dictionary<string, string> files = new Dictionary<string, string>();
            private readonly Rng rng;

            public UnreliableStore(Rng rng)
            {
                this.rng = rng;
            }

            public bool TryLoad(string name, out string text)
            {
                bool isThere = files.TryGetValue(name, out text);
                if (isThere && rng.Chance(0.05f))
                {
                    text = text.Substring(0, text.Length / 2);
                }

                return isThere;
            }

            public bool TrySave(string name, string text)
            {
                if (rng.Chance(0.1f))
                {
                    return false;
                }

                files[name] = text;
                return true;
            }

            public bool TryRecover(string name, out string text)
            {
                text = null;
                return false;
            }

            public void Delete(string name)
            {
                files.Remove(name);
            }
        }
    }
}
