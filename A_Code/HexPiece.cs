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
            // Aquí podrías añadir la lógica para mover la pieza usando el mouse, teclado, etc.
            if (Input.GetMouseButtonDown(1)) {
                Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                Vector3Int tilePos = hexBoard.tilemap.WorldToCell(mouseWorldPos);
                
                if (hexBoard.IsTileAvailable(tilePos)) {
                    MoveTo(tilePos);
                }
            }
        }
    }

    void OnMouseDown() {
        isSelected = !isSelected;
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