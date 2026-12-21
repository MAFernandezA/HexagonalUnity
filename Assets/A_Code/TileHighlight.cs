using HexCombat;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TileHighlight : MonoBehaviour {
    public Tilemap hexTilemap;
    public Tilemap highlightTilemap;
    public Tile highlightTile;

    private Vector3Int previousMousePosition;
    private bool hasPreviousCell; 

    void Awake() {
        if (hexTilemap != null && hexTilemap != highlightTilemap)
            return;

        HexBoard board = FindFirstObjectByType<HexBoard>();
        if (board != null)
            hexTilemap = board.tilemap;
    }

    void Update() {
        if (CombatSession.IsRunning)
            return;

        if (hexTilemap == null || highlightTilemap == null)
            return;

        if (!BoardInput.TryGetMouseWorld(out Vector3 worldPoint))
            return;

        Vector3Int cellPosition = hexTilemap.WorldToCell(worldPoint);
        if (hasPreviousCell && cellPosition == previousMousePosition)
            return;

        if (hasPreviousCell)
            highlightTilemap.SetTile(previousMousePosition, null);

        if (hexTilemap.HasTile(cellPosition)) {
            highlightTilemap.SetTile(cellPosition, highlightTile);
            BoardLook.PaintCell(highlightTilemap, cellPosition, BoardLook.MoveHighlight);
        }

        previousMousePosition = cellPosition;
        hasPreviousCell = true;
    }
}
