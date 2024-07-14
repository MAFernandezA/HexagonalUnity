using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour {
    public GameObject hexPiecePrefab;
    private static HexBoard hexBoard;
    public static GameManager Instance { get; private set; }
    private List<HexPiece> hexPieces = new List<HexPiece>();

    void Awake() {
        Instance = this;
    }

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
                Vector3 worldPos = hexBoard.tilemap.CellToWorld(pos);
                worldPos.z = -1;

                GameObject pieceObj = Instantiate(hexPiecePrefab, worldPos, Quaternion.identity);
                HexPiece hexPiece = pieceObj.GetComponent<HexPiece>();
                pos.z = -1;
                hexPiece.Initialize(pos, hexBoard);
                hexPieces.Add(hexPiece);
            } else {
                Debug.LogWarning($"Tile number {tileNumber} does not exist on the board.");
            }
        }
    }

    public void DeselectAllPieces() {
        foreach (HexPiece piece in hexPieces) {
            piece.Deselect();
        }
    }
}
