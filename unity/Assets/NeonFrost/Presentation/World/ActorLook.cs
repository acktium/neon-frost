using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>Merkt sich, was nur das Bild über eine Figur wissen muss: Laufphase, Rückschlag der Waffe, laufender Schlag.</summary>
    internal sealed class ActorLook
    {
        public int Id;
        public string Character = "";
        public BodyKind Body;
        public float Scale = 1f;

        /// <summary>Fußpunkt, wie er zuletzt gezeichnet wurde; gilt auch noch im Bild nach dem Tod.</summary>
        public Vec2 Pos;

        /// <summary>Laufphase in Laufbildern.</summary>
        public float Phase;

        public bool IsMoving;

        /// <summary>Restsekunden, in denen die Waffe nach einem Schuss zurückgleitet.</summary>
        public float RecoilLeft;

        /// <summary>Volle Dauer und Weite dieses Rückstoßes; je Waffe verschieden.</summary>
        public float RecoilTotal = ActorLooks.RecoilSeconds;

        public float RecoilPx = ActorLooks.RecoilPx;

        public float SwingLeft;
        public float SwingReach;
        public float SwingHalfAngle;
        public Vec2 SwingDirection;
        public string SwingWeapon = "";

        /// <summary>Restsekunden des Ausrufezeichens nach dem Entdecken.</summary>
        public float AlertLeft;

        /// <summary>Volle Dauer des laufenden Hilferufs und der laufenden Suche; daran misst sich ihr Ring.</summary>
        public float CallTotal;

        public float SearchTotal;

        internal bool WasSeen;

        public void Reset(int id)
        {
            Id = id;
            Character = "";
            Scale = 1f;
            Phase = 0f;
            IsMoving = false;
            RecoilLeft = 0f;
            SwingLeft = 0f;
            SwingWeapon = "";
            AlertLeft = 0f;
            CallTotal = 0f;
            SearchTotal = 0f;
        }
    }

    /// <summary>Führt die Merkzettel aller Figuren einer Ebene, einmal je Bild und unabhängig von der Zahl der Ansichten.</summary>
    internal sealed class ActorLooks
    {
        // Rückstoß in der Hand der Gegner; der der Brüder hängt von ihrer Waffe ab (feedback.json).
        public const float RecoilSeconds = 0.09f;
        public const float RecoilPx = 4f;
        public const float SwingSeconds = 0.16f;
        public const float AlertSeconds = 0.9f;

        // Ein Laufbild je so viel Weg; so gleiten die Füße nicht.
        private const float PxPerFrame = 24f;
        private const float MovingPxPerSecond = 12f;

        // Weiter springt keine Figur in einem Bild; darüber ist es ein Teleport ohne Schritte.
        private const float TeleportPx = 60f;

        private readonly Dictionary<int, ActorLook> _byId = new Dictionary<int, ActorLook>();
        private readonly List<ActorLook> _all = new List<ActorLook>();
        private readonly Stack<ActorLook> _spare = new Stack<ActorLook>();

        /// <summary>Neue Ebene: Kennungen beginnen von vorn.</summary>
        public void Clear()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                _spare.Push(_all[i]);
            }

            _all.Clear();
            _byId.Clear();
        }

        /// <summary>Merkzettel einer Figur; null, wenn sie noch nie im Bild stand.</summary>
        public ActorLook Find(int id)
        {
            return _byId.TryGetValue(id, out ActorLook look) ? look : null;
        }

        public void Update(FloorState floor, float alpha, float deltaSeconds)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                _all[i].WasSeen = false;
            }

            for (int i = 0; i < floor.Players.Count; i++)
            {
                Player player = floor.Players[i];
                string character = player.Brother == BrotherId.Big ? player.Class.Characters.Big : player.Class.Characters.Small;
                Follow(player, character, 1f, alpha, deltaSeconds);
            }

            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc npc = floor.Npcs[i];
                Follow(npc, npc.Character, npc.Enemy == null ? 1f : npc.Enemy.Scale, alpha, deltaSeconds);
                ActorLook look = _byId[npc.Id];
                NpcBrainState brain = npc.Brain;
                look.CallTotal = brain.CallLeft > 0f ? MathF.Max(look.CallTotal, brain.CallLeft) : 0f;
                look.SearchTotal = brain.Mood == NpcMood.Search ? MathF.Max(look.SearchTotal, brain.MoodLeft) : 0f;
            }

            Forget();
        }

        private void Follow(Actor actor, string character, float scale, float alpha, float deltaSeconds)
        {
            Vec2 pos = Vec2.Lerp(actor.PrevPos, actor.Pos, alpha);
            if (!_byId.TryGetValue(actor.Id, out ActorLook look))
            {
                look = _spare.Count > 0 ? _spare.Pop() : new ActorLook();
                look.Reset(actor.Id);
                look.Pos = pos;
                _byId.Add(actor.Id, look);
                _all.Add(look);
            }

            float way = Vec2.Distance(look.Pos, pos);
            look.IsMoving = actor.Velocity.LengthSquared > MovingPxPerSecond * MovingPxPerSecond;
            look.Phase = look.IsMoving && way < TeleportPx ? look.Phase + way / PxPerFrame : look.IsMoving ? look.Phase : 0f;
            look.Pos = pos;
            look.Character = character;
            look.Scale = scale;
            look.Body = actor.Body;
            look.RecoilLeft = MathF.Max(0f, look.RecoilLeft - deltaSeconds);
            look.SwingLeft = MathF.Max(0f, look.SwingLeft - deltaSeconds);
            look.AlertLeft = MathF.Max(0f, look.AlertLeft - deltaSeconds);
            look.WasSeen = true;
        }

        private void Forget()
        {
            int kept = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                ActorLook look = _all[i];
                if (look.WasSeen)
                {
                    _all[kept] = look;
                    kept++;
                }
                else
                {
                    _byId.Remove(look.Id);
                    _spare.Push(look);
                }
            }

            _all.RemoveRange(kept, _all.Count - kept);
        }
    }
}
