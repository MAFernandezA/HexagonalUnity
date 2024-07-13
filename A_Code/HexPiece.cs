using UnityEngine;

public class HexPiece : MonoBehaviour {
    private HexBoard hexBoard;
    private Vector3Int currentPosition;
    public bool isSelected;
    private Renderer renderer;

    void Start() {
        hexBoard = FindObjectOfType<HexBoard>();
        renderer = GetComponent<Renderer>();
        UpdateSelectionVisual();
    }

    void Update() {
        if (isSelected) {
            if (Input.GetMouseButtonDown(1)) {
                Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                mouseWorldPos.z = 0; // Asegúrate de que la coordenada Z esté a 0 para el cálculo 2D
                RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

                if (hit.collider != null) {
                    HexTile clickedTile = hit.collider.GetComponent<HexTile>();
                    if (clickedTile != null) {
                        Debug.Log($"Tile clicked: {clickedTile.tilenumber}");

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
    }

    public void MoveTo(Vector3Int newPos) {
        hexBoard.SetOccupied(currentPosition, false);
        currentPosition = newPos;
        transform.position = hexBoard.tilemap.CellToWorld(newPos);
        hexBoard.SetOccupied(currentPosition, true);
    }
}
