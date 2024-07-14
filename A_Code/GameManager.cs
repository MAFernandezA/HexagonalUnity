using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour {
    public GameObject hexPiecePrefab;
    private static HexBoard hexBoard;

    void Start() {
        hexBoard = FindObjectOfType<HexBoard>();
        List<int> initialTileNumbers = new List<int> {
            8, 5, 3,
        };
        PlaceInitialPieces(initialTileNumbers);
    }

    void PlaceInitialPieces(List<int> tileNumbers) {
        foreach (int tileNumber in tileNumbers) {
            Vector3Int pos = hexBoard.GetTilePosition(tileNumber);
            if (pos != Vector3Int.zero) {
                // Ajustar la coordenada Z a -1
                Vector3 worldPos = hexBoard.tilemap.CellToWorld(pos);
                worldPos.z = -1;

                GameObject pieceObj = Instantiate(hexPiecePrefab, worldPos, Quaternion.identity);
                HexPiece hexPiece = pieceObj.GetComponent<HexPiece>();
                hexPiece.Initialize(pos, hexBoard);
            } else {
                Debug.LogWarning($"Tile number {tileNumber} does not exist on the board.");
            }
        }
    }
}
