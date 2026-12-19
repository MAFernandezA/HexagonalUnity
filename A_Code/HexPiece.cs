using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

public class HexPiece : MonoBehaviour {
    private HexBoard hexBoard;
    private Vector3Int currentPosition;
    public bool isSelected;
    private SpriteRenderer spriteRenderer;
    public int currentTileNumber;
    private readonly List<Collider2D> overlapResults = new List<Collider2D>();
    
    public string highlightTilemapName;
    private Tilemap availableTilemap;
    public Tile highlightTile;

    [Tooltip("Alcance en pasos hexagonales. 2 reproduce el movimiento que definía el diccionario.")]
    public int movementRange = 2;

    void Start() {
        // Buscar el Tilemap por nombre en la escena
        GameObject tilemapObject = GameObject.Find(highlightTilemapName);
        if (tilemapObject != null) {
            availableTilemap = tilemapObject.GetComponent<Tilemap>();
            if (availableTilemap == null) {
                Debug.LogError("El GameObject encontrado no tiene un componente Tilemap.");
            }
        } else {
            Debug.LogError("No se encontró un GameObject con el nombre especificado.");
        }
        
        if (hexBoard == null)
            hexBoard = FindFirstObjectByType<HexBoard>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        UpdateSelectionVisual();
    }

    void Update() {
        if (hexBoard == null)
            return;

        currentTileNumber = GetCurrentTileNumber;

        if (BoardInput.WasLeftPressed() && PointerIsOverThisPiece()) {
            isSelected = !isSelected;
            Debug.Log($"Piece selected: {isSelected}");
            UpdateSelectionVisual();
        }

        if (isSelected) {
            HighlightTiles();
            if (BoardInput.WasRightPressed())
                TryMoveToTileUnderCursor();
        } else {
            ClearHighlights();
        }
    }

    bool PointerIsOverThisPiece() {
        int count = BoardInput.OverlapMouse(overlapResults);
        for (int i = 0; i < count; i++) {
            if (overlapResults[i].gameObject == gameObject)
                return true;
        }

        return false;
    }

    void TryMoveToTileUnderCursor() {
        int count = BoardInput.OverlapMouse(overlapResults);
        for (int i = 0; i < count; i++) {
            HexTile clickedTile = overlapResults[i].GetComponent<HexTile>();
            if (clickedTile == null)
                continue;

            Debug.Log($"Tile clicked: {clickedTile.tileNumber}");

            if (hexBoard.IsTileAvailable(clickedTile.position) && IsMoveValid(clickedTile.position))
                MoveTo(clickedTile.position);
            else
                Debug.Log("Tile not available or move not valid");

            return;
        }
    }

    void UpdateSelectionVisual() {
        if (spriteRenderer != null)
            spriteRenderer.color = isSelected ? Color.gray : Color.white;
    }

    public void Initialize(Vector3Int startPos, HexBoard board) {
        hexBoard = board;
        currentPosition = new Vector3Int(startPos.x, startPos.y, 0);
        Vector3 worldPos = hexBoard.tilemap.CellToWorld(currentPosition);
        worldPos.z = -1f;
        transform.position = worldPos;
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
    
        // Convertir la posición de celda a la posición del mundo
        Vector3 worldPos = hexBoard.tilemap.CellToWorld(newPos);
        worldPos.z = -1;
        transform.position = worldPos;

        hexBoard.SetOccupied(currentPosition, true);
        HexTile destination = hexBoard.GetHexTile(newPos);
        Debug.Log(destination != null
            ? $"Moved to Tile: {destination.tileNumber}"
            : $"Moved to {newPos}, pero esa casilla no existe.");
    }

    public int GetCurrentTileNumber {
        get {
            if (hexBoard == null)
                return -1;

            HexTile currentTile = hexBoard.GetHexTile(currentPosition);
            return currentTile != null ? currentTile.tileNumber : -1; // -1 si no hay casilla actual
        }
    }

    bool IsMoveValid(Vector3Int targetPosition) {
        int distance = HexCoordinates.Distance(currentPosition, targetPosition);
        return distance > 0 && distance <= movementRange;
    }
    
    public void HighlightTiles() {
        if (availableTilemap == null || hexBoard == null)
            return;

        ClearHighlights();

        foreach (HexTile tile in hexBoard.Tiles) {
            if (IsMoveValid(tile.position))
                availableTilemap.SetTile(tile.position, highlightTile);
        }
    }


    public void ClearHighlights() {
        if (availableTilemap != null)
            availableTilemap.ClearAllTiles();
    }
}
