using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Diagnose;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using UnityEngine;

namespace NeonFrost.Host.Diagnose
{
    /// <summary>
    /// Startparameter -bildtest: spielt feste Szenen ohne Fenster und Ton in ein Bild im Speicher und legt es als PNG ab.
    /// So lässt sich ansehen, was Unity wirklich zeichnet. Spielstände bleiben im Speicher.
    /// </summary>
    internal sealed class PictureTest
    {
        private const int Height = 720;

        // Gemessen wird in der Größe eines üblichen Bildschirms.
        private const int MeasuredHeight = 1080;
        private const float FrameSeconds = 1f / 60f;
        private const ulong BotSeed = 1UL;
        private const int BotSteps = 60 * 60 * 15;

        private readonly RawInput _raw = new RawInput();
        private readonly IContentSource _source;
        private readonly FrameRenderer _renderer;
        private readonly PictureStage _stage;
        private readonly string _target;
        private readonly Queue<PictureScene> _waiting;
        private readonly ContentDb _content;
        private PictureScene _scene;
        private FrameMeter _meter;
        private GameApp _app;
        private int _frame;

        /// <param name="only">Name einer einzigen Szene oder null für alle.</param>
        public PictureTest(Transform parent, FrameRenderer renderer, IContentSource source, ContentDb content, string target, string only)
        {
            _renderer = renderer;
            _stage = new PictureStage(parent, renderer);
            _source = source;
            _content = content;
            _target = Path.GetFullPath(target);
            _waiting = new Queue<PictureScene>(PictureScene.All().FindAll(scene => only == null || scene.Name == only));
            if (_waiting.Count == 0)
            {
                throw new ArgumentException("Die Szene \"" + only + "\" gibt es nicht. Namen stehen in Presentation/Diagnose/PictureScene.cs.");
            }

            Directory.CreateDirectory(_target);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        /// <summary>Rechnet ein Bild. Wahr, wenn alle Szenen fertig sind.</summary>
        public bool Step()
        {
            if (_scene == null)
            {
                if (_waiting.Count == 0)
                {
                    return true;
                }

                Begin(_waiting.Dequeue());
            }

            PicturePilot.Release(_raw);
            _scene.Drive(_app, _raw, _frame++);
            _app.Update(_raw, FrameSeconds);
            _renderer.Apply(_app.Frame, new ScreenFrame(_stage.Picture.width, _stage.Picture.height));
            _meter?.EndWork();
            _stage.Draw();
            _meter?.EndFrame(_stage.Picture);
            if (_frame >= _scene.Frames)
            {
                Finish();
            }

            return false;
        }

        private void Begin(PictureScene scene)
        {
            _scene = scene;
            _frame = 0;
            _meter = scene.IsMeasured ? new FrameMeter() : null;
            ContentDb content = scene.Edits.Length > 0 ? ContentLoader.Load(StartPlaces.Edit(_source, scene.Edits)).Db : _content;
            bool hasLevel = scene.Level.Length > 0;
            var start = new StartOptions
            {
                SkipsMenus = hasLevel, Level = scene.Level, StartFloor = hasLevel ? content.Levels[scene.Level].Floor : 1
            };

            var saves = new MemorySaveStore();
            if (scene.NeedsRest)
            {
                saves.TrySave(SaveNames.Run, PlayFirstFloor(content));
            }

            _app = new GameApp(content, saves, null, start);
            _app.Settings.Set("screen", scene.ScreenMode);
            DisplaySettings.ShowDetail(_app.Settings);
            _stage.Begin(scene.IsMeasured ? MeasuredHeight : Height);
        }

        private void Finish()
        {
            Save(_stage.Picture, Path.Combine(_target, _scene.Name + ".png"));
            FramePlan plan = _app.Frame;
            Debug.Log("BILD " + _scene.Name + ": nach " + _frame + " Bildern, " + plan.ViewCount + " Ansicht(en), "
                + plan.View(0).Sprites.Count + " Bilder und " + plan.View(0).Lights.Count + " Lichter in der ersten, "
                + plan.Ui.Count + " Teile der Oberfläche");
            if (_meter != null)
            {
                Debug.Log("MESSUNG " + _scene.Name + ", " + _stage.Picture.width + " x " + _stage.Picture.height + ": "
                    + _meter.Describe());
            }

            _scene = null;
            _meter = null;
        }

        // Der Bot spielt allein im Kern, ohne Bild; nach der Ebene sitzen beide am Lagerfeuer.
        private static string PlayFirstFloor(ContentDb content)
        {
            var start = new StartOptions();
            var bot = new BotRun(content, new RunSetup(BotSeed, start.BigClass, start.SmallClass, new RunOptions(), 1, ""));
            return bot.PlayFloor(BotSteps).Outcome == BotOutcome.Done
                ? bot.Session.CreateSave().Text
                : throw new InvalidOperationException("Der Bot schafft Ebene 1 nicht mehr; versuche ein anderes BotSeed.");
        }

        // Ein leeres Bild ist ein Fehler: Sonst meldete der Test Erfolg, obwohl niemand etwas gezeichnet hat.
        private static void Save(RenderTexture picture, string file)
        {
            var copy = new Texture2D(picture.width, picture.height, TextureFormat.RGB24, false);
            RenderTexture.active = picture;
            copy.ReadPixels(new Rect(0f, 0f, picture.width, picture.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(file, copy.EncodeToPNG());
            Color32[] pixels = copy.GetPixels32();
            if (Array.TrueForAll(pixels, pixel => pixel.Equals(pixels[0])))
            {
                Debug.LogError("Das Bild " + Path.GetFileName(file) + " ist leer; Unity hat nichts gezeichnet.");
            }

            UnityEngine.Object.Destroy(copy);
        }
    }
}
