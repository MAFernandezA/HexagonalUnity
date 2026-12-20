using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Pinta el mapa de la escena antes de que HexBoard cree las casillas.
// Los layouts son simétricos: el Equipo 2 es el espejo de 180 grados del Equipo 1.
[DefaultExecutionOrder(-100)]
public class MapBuilder : MonoBehaviour {
    public Tilemap tilemap;
    public TileBase teamOneTile;
    public TileBase neutralTile;
    public TileBase teamTwoTile;
    public string layout = "llanura";

    void Awake() {
        if (tilemap == null)
            tilemap = FindBoardTilemap();
        if (tilemap == null || teamOneTile == null || neutralTile == null || teamTwoTile == null) {
            Debug.LogError("MapBuilder no tiene tilemap o tiles asignados.");
            return;
        }

        tilemap.ClearAllTiles();
        List<Vector3Int> cells = layout == "paso" ? BuildPaso() : BuildLlanura();
        for (int i = 0; i < cells.Count; i++) {
            Vector3Int cell = cells[i];
            tilemap.SetTile(cell, TileFor(cell, cells));
        }

        tilemap.CompressBounds();
    }

    TileBase TileFor(Vector3Int cell, List<Vector3Int> cells) {
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        for (int i = 0; i < cells.Count; i++) {
            float x = tilemap.CellToWorld(cells[i]).x;
            if (x < minX)
                minX = x;
            if (x > maxX)
                maxX = x;
        }

        float xCell = tilemap.CellToWorld(cell).x;
        float band = (maxX - minX) * 0.28f;
        if (xCell <= minX + band)
            return teamOneTile;
        if (xCell >= maxX - band)
            return teamTwoTile;
        return neutralTile;
    }

    static List<Vector3Int> BuildLlanura() {
        var cells = new List<Vector3Int>();
        const int radius = 6;
        for (int z = -radius; z <= radius; z++) {
            for (int x = -radius; x <= radius; x++) {
                int y = -x - z;
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), Mathf.Abs(z)) > radius)
                    continue;
                cells.Add(CubeToOffset(x, z));
            }
        }

        return cells;
    }

    static List<Vector3Int> BuildPaso() {
        var cells = new List<Vector3Int>();
        const int radius = 8;
        for (int z = -4; z <= 4; z++) {
            for (int x = -radius; x <= radius; x++) {
                int y = -x - z;
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), Mathf.Abs(z)) > radius)
                    continue;
                // El centro se estrecha un poco y los extremos de equipo quedan anchos.
                if (Mathf.Abs(x) <= 2 && Mathf.Abs(z) >= 4)
                    continue;
                cells.Add(CubeToOffset(x, z));
            }
        }

        return cells;
    }

    static Vector3Int CubeToOffset(int x, int z) {
        int column = x + (z - (z & 1)) / 2;
        return new Vector3Int(column, z, 0);
    }

    static Tilemap FindBoardTilemap() {
        Tilemap[] maps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
        for (int i = 0; i < maps.Length; i++) {
            if (maps[i] != null && maps[i].name == "Tilemap")
                return maps[i];
        }

        return null;
    }
}
