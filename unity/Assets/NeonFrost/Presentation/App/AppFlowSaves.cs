using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;

namespace NeonFrost.Presentation.App
{
    /// <summary>Liest und schreibt für den AppFlow den laufenden Durchgang und die Einstellungen.</summary>
    internal sealed class AppFlowSaves
    {
        private readonly ContentDb _content;
        private readonly ISaveStore _store;

        public AppFlowSaves(ContentDb content, ISaveStore store)
        {
            _content = content;
            _store = store;
        }

        /// <summary>Wahr, wenn ein Spielstand beschädigt war und auch seine Sicherung nicht half; bis zum nächsten Schreiben.</summary>
        public bool IsBroken { get; private set; }

        /// <summary>Wahr, wenn statt des beschädigten Spielstands seine Sicherung gilt; bis zum nächsten Schreiben.</summary>
        public bool IsFromBackup { get; private set; }

        /// <summary>Kam in diesem Bild ein Klon-Chip dazu oder ging einer verloren?</summary>
        public static bool HasChipChange(IReadOnlyList<SimEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind == SimEventKind.ChipsChanged)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gültiger Spielstand oder null. Ein beschädigter wird beiseite gelegt und die Sicherung versucht.</summary>
        public SaveGame Read()
        {
            SaveGame save = null;
            bool isFound = SaveReader.TryRead(_store, SaveNames.Run, text => SaveGame.TryRead(_content, text, out save, out _), out _,
                out bool wasDamaged);
            if (wasDamaged)
            {
                IsFromBackup = isFound;
                IsBroken = !isFound;
            }

            return isFound ? save : null;
        }

        /// <summary>Schreibt den Stand; nach dem Ende eines Laufs gibt es keinen mehr. Falsch, wenn Speichern nicht ging.</summary>
        public bool Write(GameSession session)
        {
            IsBroken = false;
            IsFromBackup = false;
            SaveGame save = session.CreateSave();
            if (save != null)
            {
                return _store.TrySave(SaveNames.Run, save.Text);
            }

            _store.Delete(SaveNames.Run);
            return true;
        }

        public bool WriteSettings(AppSettings settings)
        {
            return _store.TrySave(SaveNames.Settings, settings.Write());
        }
    }
}
