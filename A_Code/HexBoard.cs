using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class HexBoard : MonoBehaviour {
    public Tilemap tilemap;
    public GameObject hexTilePrefab; // Prefab con el script HexTile
    private Dictionary<Vector3Int, HexTile> hexTiles = new Dictionary<Vector3Int, HexTile>();

    void Awake() {
        if (tilemap == null) {
            Debug.LogError("HexBoard no tiene un Tilemap asignado.");
            return;
        }

        if (hexTilePrefab == null) {
            Debug.LogError("HexBoard no tiene asignado el prefab de casilla.");
            return;
        }

        InitializeBoard();
    }

    void InitializeBoard() {
        int tileNumber = 1; // Inicializamos el número de tile

        foreach (Vector3Int pos in tilemap.cellBounds.allPositionsWithin) {
            if (!tilemap.HasTile(pos))
                continue;

            GameObject hexTileObj = Instantiate(hexTilePrefab, tilemap.CellToWorld(pos), Quaternion.identity);
            HexTile hexTile = hexTileObj.GetComponent<HexTile>();
            hexTile.Initialize(pos, tileNumber); // Inicializamos el hexTile con su número de tile
            tileNumber++; // Incrementamos el número de tile para el siguiente hexTile

            hexTiles.Add(pos, hexTile);
        }
    }

    public HexTile GetHexTile(Vector3Int pos) {
        Vector3Int adjustedPos = new Vector3Int(pos.x, pos.y, 0);
        if (hexTiles.ContainsKey(adjustedPos))
            return hexTiles[adjustedPos];
        return null;
    }
    
    public HexTile GetHexTile(int tileNumber) {
        foreach (var tile in hexTiles.Values) {
            if (tile.tileNumber == tileNumber) {
                return tile;
            }
        }
        return null;
    }
    
    public Vector3Int GetTilePosition(int tileNumber) {
        HexTile tile = GetHexTile(tileNumber);
        return tile != null ? tile.position : Vector3Int.zero;
    }

    public IEnumerable<HexTile> Tiles {
        get { return hexTiles.Values; }
    }



    public bool IsTileAvailable(Vector3Int pos) {
        HexTile hexTile = GetHexTile(pos);
        return hexTile != null && !hexTile.isOccupied;
    }

    public void SetOccupied(Vector3Int pos, bool occupied) {
        HexTile hexTile = GetHexTile(pos);
        if (hexTile != null) {
            hexTile.SetOccupied(occupied);
        }
    }
}