using UnityEngine;

public class GameManager : MonoBehaviour {
    public GameObject hexPiecePrefab;
    private static HexBoard hexBoard;

    void Start() {
        hexBoard = FindFirstObjectByType<HexBoard>();
        if (hexBoard == null) {
            Debug.LogError("No se encontró un HexBoard en la escena.");
            return;
        }

        PlaceInitialPiece(new Vector3Int(-2, -3, -1));
    }

    void PlaceInitialPiece(Vector3Int pos) {
        GameObject pieceObj = Instantiate(hexPiecePrefab, 
            hexBoard.tilemap.CellToWorld(pos), Quaternion.identity);
        HexPiece hexPiece = pieceObj.GetComponent<HexPiece>();
        hexPiece.Initialize(pos, hexBoard);
    }
}