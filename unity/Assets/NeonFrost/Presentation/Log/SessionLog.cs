using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;

namespace NeonFrost.Presentation.Log
{
    /// <summary>
    /// Schreibt eine Partie mit, damit Balance auf echten Partien beruht (W-20): eine JSON-Zeile je Ereignis. Es liest nur. Was
    /// es schreibt: start, floor, floor_end, kill (Boss, Cyberpsycho, Elite), mission, pickup, item, mod, rast (die Angebote
    /// am Feuer), down, revive, chip, snap (alle 10 s) und hitch (ein Bild dauerte zu lang). Keine Namen, keine Uhrzeit, keine Pfade.
    /// </summary>
    public sealed class SessionLog
    {
        /// <summary>Abstand der Momentaufnahmen in Spielsekunden.</summary>
        public const float SnapSeconds = 10f;

        /// <summary>Ein Bild, das länger braucht, ist ein Ruckler: fast zwei Bilder bei 60 je Sekunde.</summary>
        public const float HitchSeconds = 0.03f;

        private const float HitchPauseSeconds = 5f;
        private const float HitchAfterSeconds = 2f;
        private const float SaveEverySeconds = 60f;
        private const float MillisecondsPerSecond = 1000f;
        private const int MaxLines = 20000;

        private readonly LogFile _file;
        private readonly FloorTally _tally = new FloorTally();
        private readonly JsonLine _line = new JsonLine();
        private RunState _run;
        private FloorState _floor;
        private int _number;
        private float _nextSnap;
        private float _nextSave;
        private float _frameSeconds;
        private float _worstFrame;
        private int _frames;
        private float _hitchPause;
        private int _lines;
        private readonly string[] _chosen = { "", "" };
        private RunState _atFire;

        public SessionLog(ISaveStore saves)
        {
            _file = new LogFile(saves);
        }

        /// <summary>Wahr, wenn das letzte Speichern misslang; das Spiel läuft weiter.</summary>
        public bool HasFailed => _file.HasFailed;

        /// <summary>Ist das Bild gerade geteilt? Steht in jeder Momentaufnahme.</summary>
        public bool IsSplit { get; set; }

        /// <summary>Nach jedem Kernschritt; floor ist die Ebene, auf der er stattfand.</summary>
        public void NoteStep(GameSession session, FloorState floor, IReadOnlyList<SimEvent> events)
        {
            if (floor == null)
            {
                return;
            }

            if (floor != _floor)
            {
                BeginFloor(session, floor);
            }

            for (int i = 0; i < events.Count; i++)
            {
                _tally.Note(floor, events[i]);
                NoteEvent(floor, events[i]);
            }

            if (floor.Outcome != FloorOutcome.Running)
            {
                EndFloor(floor.Outcome == FloorOutcome.Completed ? "geschafft"
                    : floor.Outcome == FloorOutcome.Setback ? "rückfall" : "verloren");
                return;
            }

            if (floor.Time >= _nextSnap)
            {
                _nextSnap += SnapSeconds;
                Snap(session, floor);
            }

            if (floor.Time >= _nextSave)
            {
                _nextSave = floor.Time + SaveEverySeconds;
                _file.Save();
            }
        }

        /// <summary>Einmal je Bild, solange gespielt wird.</summary>
        public void NoteFrame(float realDeltaSeconds)
        {
            if (_floor == null)
            {
                return;
            }

            _frames++;
            _frameSeconds += realDeltaSeconds;
            _worstFrame = realDeltaSeconds > _worstFrame ? realDeltaSeconds : _worstFrame;
            _hitchPause -= realDeltaSeconds;
            if (realDeltaSeconds > HitchSeconds && _floor.Time > HitchAfterSeconds && _hitchPause <= 0f)
            {
                _hitchPause = HitchPauseSeconds;
                Add(Open("hitch").Number("ms", realDeltaSeconds * MillisecondsPerSecond));
            }
        }

        /// <summary>Pause, Menü oder Rast: jetzt stört das Speichern niemanden. Ohne laufende Partie endet die Ebene hier.</summary>
        public void Rest(GameSession session)
        {
            if (_floor != null && (session == null || session.Run != _run))
            {
                EndFloor("verlassen");
            }

            if (session != null && session.Phase == SessionPhase.Rest)
            {
                NoteFire(session.Run);
            }

            _file.Save();
        }

        private void BeginFloor(GameSession session, FloorState floor)
        {
            if (_floor != null)
            {
                EndFloor("verlassen");
            }

            BeginRun(session.Run);
            _floor = floor;
            _number = floor.Number;
            NoteImplants(session.Run);
            _nextSnap = SnapSeconds;
            _nextSave = SaveEverySeconds;
            _frames = 0;
            _frameSeconds = 0f;
            _worstFrame = 0f;
            _tally.Begin(floor);
            var missions = new List<string>();
            foreach (Objective objective in floor.Objectives)
            {
                missions.Add(objective.Def.Id);
            }

            Add(LogPlayers.Players(Open("floor").Number("etage", floor.Stage).Text("karte", _run.Level)
                .Text("viertel", floor.Def.DistrictName)
                .Texts("auftraege", missions).Text("wetter", floor.Weather.Current)
                .Number("figuren", floor.Npcs.Count).Number("chips", _run.Chips)
                .Number("geld", _run.Credits), floor));
            _file.Save();
        }

        private void BeginRun(RunState run)
        {
            if (_run == run)
            {
                return;
            }

            _run = run;
            Add(_line.Open("start").Text("seed", _run.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .Number("schadensfaktor", _run.Options.DamageTakenFactor).Number("zielhilfe", _run.Options.AimAssistFactor)
                .Flag("zusammen", _run.Options.KeepTogether));
        }

        // Je Bild am Lagerfeuer: Die Angebote kommen einmal ins Protokoll, die Wahl gilt erst beim Aufbruch.
        private void NoteFire(RunState run)
        {
            BeginRun(run);
            for (int i = 0; i < _chosen.Length; i++)
            {
                _chosen[i] = run.Rest.ChosenOf((BrotherId)i);
                if (_atFire != run && run.Rest.OffersOf((BrotherId)i).Count > 0)
                {
                    Add(_line.Open("rast").Number("ebene", run.Floor).Text("wer", FloorTally.NameOf((BrotherId)i))
                        .Texts("angebot", run.Rest.OffersOf((BrotherId)i)));
                }
            }

            _atFire = run;
        }

        private void NoteImplants(RunState run)
        {
            for (int i = 0; i < _chosen.Length && _atFire == run; i++)
            {
                if (_chosen[i].Length > 0)
                {
                    Add(Open("mod").Text("wer", FloorTally.NameOf((BrotherId)i)).Text("was", _chosen[i]).Text("woher", "rast"));
                }
            }

            _atFire = null;
        }

        private void EndFloor(string why)
        {
            FloorState floor = _floor;
            Add(LogPlayers.Players(Open("floor_end").Text("grund", why).Number("schaden_big", _tally.TakenBy(BrotherId.Big))
                .Number("schaden_small", _tally.TakenBy(BrotherId.Small)).Sums("schaden_durch", _tally.BySource)
                .Number("niedergaenge", _tally.Downs).Number("besiegt", _tally.Kills).Number("faehigkeiten", _tally.Abilities)
                .Number("chips", _run.Chips).Number("geld", _run.Credits), floor));
            _floor = null;
            _file.Save();
        }

        private void NoteEvent(FloorState floor, in SimEvent happened)
        {
            switch (happened.Kind)
            {
                case SimEventKind.Death:
                    NoteDeath(floor, happened);
                    break;
                case SimEventKind.ObjectiveChanged:
                    NoteMission(floor, happened);
                    break;
                case SimEventKind.PickedUp when happened.Key != "credits" && happened.Key != "ammo":
                    Add(Open("pickup").Text("wer", _tally.NameOf(happened.SourceId)).Text("was", happened.Key)
                        .Number("preis", happened.Amount2));
                    break;
                case SimEventKind.ItemUsed:
                    Add(Open("item").Text("wer", _tally.NameOf(happened.SourceId)).Text("was", happened.Key));
                    break;
                case SimEventKind.ModInstalled:
                    Add(Open("mod").Text("wer", _tally.NameOf(happened.SourceId)).Text("was", happened.Key));
                    break;
                case SimEventKind.Downed when floor.FindActor(happened.TargetId) is Player down:
                    Add(LogPlayers.Tile(Open("down").Text("wer", _tally.NameOf(down.Id)).Text("durch", _tally.LastSourceOf(down.Brother))
                        .Flag("boss", IsBossFight(floor)), floor, down));
                    break;
                case SimEventKind.Revived:
                    Add(Open("revive").Text("wer", _tally.NameOf(happened.TargetId)).Text("wie", happened.Key));
                    break;
                case SimEventKind.ChipsChanged:
                    Add(Open("chip").Number("aenderung", happened.Amount).Number("uebrig", happened.Amount2));
                    break;
            }
        }

        private void NoteDeath(FloorState floor, in SimEvent happened)
        {
            Npc npc = floor.FindNpc(happened.TargetId);
            bool isPsycho = npc != null && npc.Origin.Role == SpawnRole.Psycho;
            if (!isPsycho && (happened.Flags & (HitFlags.Boss | HitFlags.Elite)) == 0)
            {
                return;
            }

            string rank = isPsycho ? "psycho" : (happened.Flags & HitFlags.Boss) != 0 ? "boss" : "elite";
            Add(Open("kill").Text("wen", happened.Key).Text("rang", rank).Text("wer", _tally.NameOf(happened.SourceId)));
        }

        private void NoteMission(FloorState floor, in SimEvent happened)
        {
            foreach (Objective objective in floor.Objectives)
            {
                if (objective.Id == happened.TargetId && objective.IsResolved)
                {
                    Add(Open("mission").Text("was", objective.Def.Id).Flag("geschafft", objective.State.Status == ObjectiveStatus.Done)
                        .Flag("neben", objective.Def.IsSide));
                    return;
                }
            }
        }

        private void Snap(GameSession session, FloorState floor)
        {
            int fighting = 0;
            foreach (Npc npc in floor.Npcs)
            {
                fighting += npc.IsStanding && npc.Brain.Mood == NpcMood.Combat ? 1 : 0;
            }

            int open = 0;
            foreach (Objective objective in floor.Objectives)
            {
                open += objective.IsResolved ? 0 : 1;
            }

            float rate = _frameSeconds > 0f ? _frames / _frameSeconds : 0f;
            Add(LogPlayers.Players(Open("snap").Number("kaempfen", fighting).Number("figuren", floor.Npcs.Count)
                .Number("kugeln", floor.Projectiles.Count).Text("wetter", floor.Weather.Current)
                .Flag("geteilt", IsSplit).Number("alarm", floor.Alarm.Left)
                .Number("sterne", session.Run.Wanted.Stars).Number("geld", session.Run.Credits).Number("faehigkeiten", _tally.Abilities)
                .Number("offen", open).Number("bilder", rate).Number("laengstes_ms", _worstFrame * MillisecondsPerSecond), floor));
            _frames = 0;
            _frameSeconds = 0f;
            _worstFrame = 0f;
        }

        private JsonLine Open(string kind)
        {
            return _line.Open(kind).Number("ebene", _number).Number("bei", _floor.Time);
        }

        private static bool IsBossFight(FloorState floor)
        {
            foreach (Npc npc in floor.Npcs)
            {
                if (npc.IsBoss && npc.IsStanding)
                {
                    return true;
                }
            }

            return false;
        }

        // Eine Partie, die tagelang offen steht, soll weder Speicher noch Platte füllen.
        private void Add(JsonLine line)
        {
            string text = line.Close();
            if (_lines < MaxLines)
            {
                _lines++;
                _file.Add(text);
            }
        }
    }
}
