using NeonFrost.Core.Defs.Assets;
using NeonFrost.Presentation.Frame;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Zeigt ein Bild der Welt mit bis zu drei Renderern: Farbe, Leuchtebene, weißer Trefferblitz. Alle hängen am selben
    /// Objekt und liegen darum immer deckungsgleich. Unverändertes fasst er nicht an.
    /// </summary>
    internal sealed class SpriteSlot
    {
        /// <summary>So viele Plätze in der Zeichenreihenfolge braucht ein Bild.</summary>
        public const int OrdersPerSprite = 3;

        private readonly SpriteStore _store;
        private readonly HostMaterials _materials;
        private readonly GameObject _object;
        private readonly SpriteRenderer _color;
        private SpriteRenderer _glow;
        private SpriteRenderer _flash;
        private SpriteDraw _shown;
        private int _order = int.MinValue;

        public SpriteSlot(Transform parent, SpriteStore store, HostMaterials materials)
        {
            _store = store;
            _materials = materials;
            _object = new GameObject("Bild");
            _object.transform.SetParent(parent, false);
            _color = _object.AddComponent<SpriteRenderer>();
        }

        public void Show(in SpriteDraw draw, int view, int order)
        {
            if (!_object.activeSelf)
            {
                _object.SetActive(true);
            }

            if (_order == order && IsSame(_shown, draw))
            {
                return;
            }

            SpriteDef def = _store.Def(draw.Sprite);
            _order = order;
            _shown = draw;
            Place(draw, view, def);
            _color.sprite = _store.Color(draw.Sprite);
            _color.sharedMaterial = def.IsAdditive ? _materials.Glow : IsUnlit(draw.Layer) ? _materials.Plain : _materials.Lit;
            _color.color = WorldUnits.Tint(draw.Color);
            _color.sortingOrder = order;
            ShowLayer(ref _glow, draw.Glow > 0f ? _store.Glow(draw.Sprite) : null, _materials.Glow,
                WorldUnits.Tint(draw.Color), draw.Glow, order + 1);
            ShowLayer(ref _flash, draw.HitFlash > 0f ? _store.Color(draw.Sprite) : null, _materials.White,
                Color.white, draw.HitFlash, order + 2);
        }

        public void Hide()
        {
            if (_object.activeSelf)
            {
                _object.SetActive(false);
            }
        }

        // Ansagen, Namen und Wirkungen müssen auch im Dunkeln gleich gut zu sehen sein (W-10).
        private static bool IsUnlit(SpriteLayer layer) => layer == SpriteLayer.GroundMark || layer >= SpriteLayer.Overhead;

        private static bool IsSame(in SpriteDraw a, in SpriteDraw b)
        {
            return a.Sprite.Index == b.Sprite.Index && a.Position == b.Position && a.Size == b.Size && a.Rotation == b.Rotation
                && a.Color == b.Color && a.Glow == b.Glow && a.HitFlash == b.HitFlash && a.Flip == b.Flip
                && a.Layer == b.Layer;
        }

        private void Place(in SpriteDraw draw, int view, SpriteDef def)
        {
            Transform place = _object.transform;
            place.localPosition = WorldUnits.Point(draw.Position, view);
            place.localRotation = WorldUnits.Rotation(draw.Rotation);

            // Negative Größe spiegelt am Ankerpunkt.
            float x = draw.Size.X / def.Width * ((draw.Flip & SpriteFlip.Horizontal) != 0 ? -1f : 1f);
            float y = draw.Size.Y / def.Height * ((draw.Flip & SpriteFlip.Vertical) != 0 ? -1f : 1f);
            place.localScale = new Vector3(x, y, 1f);
        }

        // Der Renderer entsteht erst, wenn er gebraucht wird; sprite null heißt: aus.
        private void ShowLayer(ref SpriteRenderer layer, Sprite sprite, Material material, Color tint, float strength, int order)
        {
            if (layer == null)
            {
                if (sprite == null)
                {
                    return;
                }

                var child = new GameObject("Schicht");
                child.transform.SetParent(_object.transform, false);
                layer = child.AddComponent<SpriteRenderer>();
                layer.sharedMaterial = material;
            }

            layer.enabled = sprite != null;
            layer.sprite = sprite;
            tint.a *= strength;
            layer.color = tint;
            layer.sortingOrder = order;
        }
    }
}
