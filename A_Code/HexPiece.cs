using UnityEngine;

public class HexPiece : MonoBehaviour {
    private HexBoard hexBoard;
    private Vector3Int currentPosition;
    public bool isSelected;
    private Renderer renderer;
    public int currentTileNumber;

    void Start() {
        hexBoard = FindObjectOfType<HexBoard>();
        renderer = GetComponent<Renderer>();
        UpdateSelectionVisual();
    }

    void Update() {
        currentTileNumber = GetCurrentTileNumber;
        if (isSelected) {
            if (Input.GetMouseButtonDown(1)) {
                Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                mouseWorldPos.z = 0;
                RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

                if (hit.collider != null) {
                    HexTile clickedTile = hit.collider.GetComponent<HexTile>();
                    if (clickedTile != null) {
                        Debug.Log($"Tile clicked: {clickedTile.tileNumber}");

                        if (hexBoard.IsTileAvailable(clickedTile.position)) {
                            MoveTo(clickedTile.position);
                        } else {
                            Debug.Log("Tile not available");
                        }
                    }
                }
            }
        }
    }

    void OnMouseDown() {
        isSelected = !isSelected;
        Debug.Log($"Piece selected: {isSelected}");
        UpdateSelectionVisual();
    }

    void UpdateSelectionVisual() {
        if (renderer != null) {
            renderer.material.color = isSelected ? Color.gray : Color.white;
        }
    }

    public void Initialize(Vector3Int startPos, HexBoard board) {
        hexBoard = board;
        currentPosition = startPos;
        transform.position = hexBoard.tilemap.CellToWorld(startPos);
        hexBoard.SetOccupied(currentPosition, true);
        
        HexTile tile = hexBoard.GetHexTile(startPos);
        if (tile != null) {
            Debug.Log($"Initialized on Tile: {tile.tileNumber}");
        } else {
            Debug.Log($"No HexTile found at position {startPos}");
        }
    }

    public void MoveTo(Vector3Int newPos) {
        hexBoard.SetOccupied(currentPosition, false);
        currentPosition = newPos;
        transform.position = hexBoard.tilemap.CellToWorld(newPos);
        hexBoard.SetOccupied(currentPosition, true);
        Debug.Log($"Moved to Tile: {hexBoard.GetHexTile(newPos).tileNumber}");
    }
    
    public int GetCurrentTileNumber {
        get {
            HexTile currentTile = hexBoard.GetHexTile(currentPosition);
            return currentTile != null ? currentTile.tileNumber : -1; // -1 si no hay casilla actual
        }
    }
}
