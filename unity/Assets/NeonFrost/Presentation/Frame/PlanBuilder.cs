using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Feedback;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>
    /// Füllt die Ansichten eines Bildplans aus dem Zustand der Ebene. Er liest nur; Kamera und Zahl der Ansichten stehen
    /// schon fest. Was gemalt wird, entscheiden die Maler in Presentation/World; hier stehen Reihenfolge und Zeit.
    /// </summary>
    public sealed class PlanBuilder
    {
        // Oben ist nur die Wandkrone zu sehen; darum hält die Kamera dort später an als an den anderen Rändern.
        private const float TopMarginPx = 18f;

        // Was so weit außerhalb steht, kann noch ins Bild ragen (höchstes Prop, Figur mit Waffe, Bildwackeln).
        private const float OverhangPx = 120f;

        // So weit kann das Wackeln das Bild verschieben; dort darf keine Lücke im Boden sein.
        private const float ShakeRoomPx = 16f;

        // Nach einem Ruckler springen Effekte nicht, sie laufen höchstens so viel weiter.
        private const float MaxEffectSeconds = 0.1f;

        // Fehlende Bilder nennt der Plan oben links beim Namen, höchstens so viele.
        private const int MaxMissingLines = 6;
        private static readonly Rgba MissingBack = new Rgba(255, 0, 200, 230);

        private readonly SpriteCatalog _sprites;
        private readonly PaintScene _scene = new PaintScene();
        private readonly ActorLooks _looks = new ActorLooks();
        private readonly TileLayer _tiles;
        private readonly PropArt _propArt;
        private readonly PropPainter _props;
        private readonly PickupPainter _pickups;
        private readonly TelegraphPainter _telegraphs;
        private readonly ActorPainter _actors;
        private readonly ProjectilePainter _projectiles;
        private readonly LightPainter _lights;
        private readonly OutbreakPainter _outbreak;
        private readonly GangPainter _gangs;
        private readonly CityPainter _city;
        private readonly VehiclePainter _vehicles;
        private readonly WeatherPainter _weather;
        private readonly PowerLight _power;
        private readonly DistrictLightPainter _districtLights;
        private readonly LightStringPainter _strings;
        private readonly SmokePainter _smoke;
        private readonly SkyPainter _sky;
        private readonly LeafPainter _leaves;
        private readonly GuardLinks _guards;
        private readonly HeadLabels _labels;
        private readonly EntranceRing _entrance;
        private readonly StreetDecor _decor;
        private readonly DanceFloorPainter _dance;
        private readonly TowerView _towerView;
        private readonly WallSigns _signs;
        private readonly HeadBars _headBars;
        private readonly RoofStates _roofs;
        private readonly RoofPainter _roofPainter;
        private FloorState _floor;
        private float _time;

        public PlanBuilder(ContentDb content, SpriteCatalog sprites)
        {
            _sprites = sprites;
            sprites.Describe(content.Sprites);
            SceneTuning scene = content.Tuning.Scene;
            var tileSet = new TileSet(content.Sprites.Tiles, sprites, scene.Ground.ForecourtDistrict);
            var art = new CharacterArt(content, sprites);
            _tiles = new TileLayer(new FloorPainter(tileSet, sprites, scene.Ground.SnowTone), new StreetPainter(scene, sprites),
                new WallPainter(content.Sprites.Tiles, tileSet));
            _propArt = new PropArt(content.Sprites, sprites);
            _props = new PropPainter(_propArt, sprites);
            _pickups = new PickupPainter(content, sprites);
            _telegraphs = new TelegraphPainter(new ShapePen(sprites), content.Tuning.Weather);
            _actors = new ActorPainter(content.Tuning.Feedback.HitLook, sprites, art, _looks, new ActorMarks(content, sprites),
                new HideoutPainter(content.Tuning.Hideout, sprites), new HeadSigns(content.Tuning.Feedback, sprites));
            _projectiles = new ProjectilePainter(sprites);
            Effects = new WorldEffects(content, sprites, art, _looks);
            _outbreak = new OutbreakPainter(content, sprites, art, Effects);
            _gangs = new GangPainter(sprites);
            _city = new CityPainter(sprites, Effects);
            _vehicles = new VehiclePainter(sprites);
            _decor = new StreetDecor(scene, sprites);
            _dance = new DanceFloorPainter(scene.Ground, sprites);
            _towerView = new TowerView(scene.TowerView, sprites);
            _signs = new WallSigns(scene.Signs, sprites);
            _headBars = new HeadBars(sprites, art, _looks);
            _roofs = new RoofStates(scene.Roofs);
            _roofPainter = new RoofPainter(_roofs, scene.Roofs, content.Sprites.Tiles, sprites);
            _scene.Roofs = _roofs;
            _power = new PowerLight(scene.Power);
            _lights = new LightPainter(sprites, Effects, scene, _power);
            _weather = new WeatherPainter(scene.Sky, scene.Seasons);
            _districtLights = new DistrictLightPainter(scene, sprites, _power);
            _strings = new LightStringPainter(scene.Strings, scene.Seasons, sprites, _power);
            _smoke = new SmokePainter(scene.Smoke, sprites, _propArt);
            _sky = new SkyPainter(scene.Sky, sprites);
            _leaves = new LeafPainter(scene.Seasons, sprites);
            _guards = new GuardLinks(sprites);
            _labels = new HeadLabels(content);
            _entrance = new EntranceRing(content.Tuning.Entrances, sprites);
            Mood = new ScreenMood(content.Tuning.Feedback);
            Numbers = new DamageNumbers(content.Tuning.Feedback, new UiTexts(content));
            Gains = new GainNumbers(content.Tuning.Feedback, new UiTexts(content));
            Words = new FloatingWords(content.Tuning.Feedback);
            HurtDirections = new HurtDirections(content.Tuning.Feedback, sprites);
        }

        /// <summary>Kurzlebiges der Welt; der FeedbackDirector füttert es mit Ereignissen.</summary>
        internal WorldEffects Effects { get; }

        /// <summary>Goldene Funken hinter den Brüdern; der FeedbackDirector schaltet sie nach den Einstellungen.</summary>
        internal GoldTrail Trail { get; } = new GoldTrail();

        internal ScreenMood Mood { get; }
        internal DamageNumbers Numbers { get; }
        internal GainNumbers Gains { get; }
        internal FloatingWords Words { get; }
        internal HurtDirections HurtDirections { get; }

        /// <summary>Zählt, wie oft Boden und Wände neu berechnet wurden.</summary>
        internal int TileVersion => _tiles.Version;

        /// <summary>Faktor der Option "Blitze" auf aufblitzende Lichter.</summary>
        internal float FlashLightFactor
        {
            set => _lights.FlashFactor = value;
        }

        /// <summary>Weltrechteck, an dem die Kamera anhält: die Karte ohne ihre äußerste Kachelreihe.</summary>
        public static RectF CameraBounds(TileMap map)
        {
            float side = map.TileSize;
            return new RectF(side, TopMarginPx, map.Bounds.Width - side * 2f, map.Bounds.Height - side - TopMarginPx);
        }

        /// <param name="alpha">Anteil zwischen vorletztem (0) und letztem Schritt (1).</param>
        public void Build(FramePlan plan, FloorState floor, float alpha)
        {
            EnterFloor(floor);
            float now = (floor.Tick + alpha) * Sim.Dt;
            float delta = MathUtil.Clamp(now - _time, 0f, MaxEffectSeconds);
            _time = now;
            _tiles.Refresh(floor);
            _roofs.Update(floor, delta);
            plan.Roofs = _roofs;
            _roofPainter.Refresh(floor);
            _propArt.Refresh(floor);
            _lights.Refresh(floor);
            _districtLights.Refresh(floor);
            _strings.Refresh(floor);
            _signs.Refresh(floor);
            _power.Update(floor, delta);
            _sky.Update(floor.Weather.Wind, delta);
            _leaves.Update(floor, delta);
            _looks.Update(floor, alpha, delta);
            _weather.Update(floor, delta);
            Effects.Update(delta);
            Trail.Update(floor, Effects.Particles, delta);
            _outbreak.Update(floor, delta);
            _city.Update(floor, delta);
            Numbers.Update(delta);
            Gains.Update(delta);
            Words.Update(delta);
            HurtDirections.Update(floor, delta);
            for (int i = 0; i < plan.ViewCount; i++)
            {
                ViewPlan view = plan.View(i);
                RectF seen = view.VisibleWorld;
                _scene.Begin(floor, seen.Inflate(ShakeRoomPx), seen.Inflate(OverhangPx), alpha, now);
                PaintView(view, plan.ViewCount > 1);
            }

            Mood.Paint(plan, floor);
            _labels.Paint(plan, floor, alpha);
            Numbers.Paint(plan);
            Gains.Paint(plan, floor);
            Words.Paint(plan);
            NameMissing(plan);
        }

        /// <summary>Beginnt eine Ebene: Nichts Kurzlebiges der alten bleibt. Dieselbe Ebene noch einmal ändert nichts.</summary>
        internal void EnterFloor(FloorState floor)
        {
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            _time = floor.Tick * Sim.Dt;
            _looks.Clear();
            _weather.Clear();
            Effects.Clear();
            Numbers.Clear();
            Gains.Clear();
            Words.Clear();
            HurtDirections.Clear();
            _power.Clear();
            Mood.Clear();
        }

        private void PaintView(ViewPlan view, bool isHalf)
        {
            _tiles.CopyTo(_scene);
            _towerView.Paint(_scene);
            _decor.Paint(_scene);
            _dance.Paint(_scene);
            _signs.Paint(_scene);
            _leaves.Paint(_scene);
            _telegraphs.Paint(_scene);
            _guards.Paint(_scene);
            _entrance.Paint(_scene);
            _districtLights.Paint(_scene);
            _props.Paint(_scene);
            _outbreak.Paint(_scene);
            _city.Paint(_scene);
            _smoke.Paint(_scene);
            _pickups.Paint(_scene);
            _actors.Paint(_scene);
            _headBars.Paint(_scene);
            _roofPainter.Paint(_scene);
            _projectiles.Paint(_scene);
            Effects.Paint(_scene);
            _lights.Paint(_scene, view, isHalf, _weather.OpenShare(_scene.Floor, view.Brother));
            _strings.Paint(_scene);
            HurtDirections.Paint(_scene, view);
            _weather.Paint(_scene.Floor, view);
            _gangs.Paint(_scene);
            _vehicles.Paint(_scene, view);
            _sky.Paint(_scene, view);
            _scene.Canvas.FlushTo(view.Sprites);
        }

        // Ein fehlendes Bild soll niemand suchen müssen: Sein Name steht im Bild.
        private void NameMissing(FramePlan plan)
        {
            for (int i = 0; i < _sprites.Missing.Count && i < MaxMissingLines; i++)
            {
                var line = new RectF(8f, 8f + i * 20f, 420f, 18f);
                plan.Ui.Add(UiItem.Panel(line, MissingBack));
                plan.Ui.Add(UiItem.Text(line, "Bild fehlt: " + _sprites.Missing[i], 13f, Rgba.White));
            }
        }
    }
}
