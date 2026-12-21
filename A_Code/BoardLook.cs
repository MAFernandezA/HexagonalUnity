using UnityEngine;
using UnityEngine.Tilemaps;

// Colores del tablero. El resaltado deja ver la casilla y la ficha que hay debajo.
public static class BoardLook {
    public static readonly Color MoveHighlight = new Color(0.10f, 0.78f, 0.95f, 0.58f);
    public static readonly Color ControlHighlight = new Color(1f, 0.42f, 0.08f, 0.62f);
    public static readonly Color PathLine = new Color(0.05f, 0.06f, 0.09f, 0.96f);
    public static readonly Color TargetArrow = new Color(0.89f, 0.11f, 0.14f, 1f);
    public static readonly Color DamageText = new Color(0.96f, 0.32f, 0.28f, 1f);
    public static readonly Color HealText = new Color(0.38f, 0.88f, 0.48f, 1f);
    public static readonly Color NeutralFill = new Color(0.86f, 0.87f, 0.89f, 1f);
    public static readonly Color NeutralEdge = new Color(0.62f, 0.64f, 0.68f, 1f);

    public static void PaintCell(Tilemap map, Vector3Int cell, Color color) {
        if (map == null)
            return;

        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, color);
    }
}
