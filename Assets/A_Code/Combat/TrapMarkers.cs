using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexCombat {
    // Círculo pequeño en la casilla de cada trampa visible.
    public class TrapMarkers : MonoBehaviour {
        readonly Dictionary<Vector3Int, SpriteRenderer> markers = new Dictionary<Vector3Int, SpriteRenderer>();
        Sprite circle;

        public void Sync(HexBoard board, IList<PlacedTrap> traps, Func<PlacedTrap, bool> visible) {
            var keep = new HashSet<Vector3Int>();
            if (board != null && board.tilemap != null && traps != null && visible != null) {
                for (int i = 0; i < traps.Count; i++) {
                    PlacedTrap trap = traps[i];
                    if (trap == null || !visible(trap) || board.GetHexTile(trap.Cell) == null)
                        continue;

                    keep.Add(trap.Cell);
                    SpriteRenderer marker = Marker(trap.Cell);
                    Vector3 world = board.tilemap.GetCellCenterWorld(trap.Cell);
                    world.y -= board.tilemap.cellSize.y * 0.22f;
                    world.z = -0.4f;
                    marker.transform.position = world;
                    marker.color = trap.Armed ? Color.white : new Color(1f, 0.78f, 0.5f, 0.55f);
                    marker.gameObject.SetActive(true);
                }
            }

            var stale = new List<Vector3Int>();
            foreach (KeyValuePair<Vector3Int, SpriteRenderer> pair in markers) {
                if (!keep.Contains(pair.Key))
                    stale.Add(pair.Key);
            }

            for (int i = 0; i < stale.Count; i++) {
                SpriteRenderer marker = markers[stale[i]];
                markers.Remove(stale[i]);
                if (marker != null)
                    Destroy(marker.gameObject);
            }
        }

        SpriteRenderer Marker(Vector3Int cell) {
            if (markers.TryGetValue(cell, out SpriteRenderer existing) && existing != null)
                return existing;

            var markerObject = new GameObject("TrapMarker");
            markerObject.transform.SetParent(transform, false);
            SpriteRenderer renderer = markerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = Circle();
            renderer.sortingOrder = 6;
            renderer.color = Color.white;
            markers[cell] = renderer;
            return renderer;
        }

        Sprite Circle() {
            if (circle != null)
                return circle;

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            float center = (size - 1) * 0.5f;
            float outer = size * 0.42f;
            float inner = size * 0.30f;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dx = x - center;
                    float dy = y - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    Color pixel = Color.clear;
                    if (distance <= outer) {
                        float edge = Mathf.Clamp01(outer - distance);
                        pixel = distance >= inner
                            ? new Color(0.98f, 0.93f, 0.78f, edge)
                            : new Color(0.72f, 0.12f, 0.16f, 1f);
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 96f);
            return circle;
        }
    }
}
