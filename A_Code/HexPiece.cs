using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;
using HexCombat;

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
        availableTilemap = FindHighlightTilemap();
        if (availableTilemap == null)
            Debug.LogError("No se encontró un GameObject con el nombre especificado.");
        
        if (hexBoard == null)
            hexBoard = FindFirstObjectByType<HexBoard>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (!CombatSession.IsRunning)
            UpdateSelectionVisual();
    }

    void Update() {
        if (CombatSession.IsRunning)
            return;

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

    public Vector3Int Cell {
        get { return currentPosition; }
    }

    public void SetColor(Color color) {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.color = color;
    }

    public void SetDefeated() {
        // El registro visual se queda en la casilla, como una trampa, pero ya no la ocupa.
        if (hexBoard != null)
            hexBoard.SetOccupied(currentPosition, false);

        SetColor(new Color(0.25f, 0.25f, 0.25f, 0.45f));
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = -1;

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;
    }

    // Uso futuro: resurrección. Vuelve a activar la ficha sin asignar todavía una habilidad.
    public void RestoreFromDefeat() {
        if (hexBoard != null)
            hexBoard.SetOccupied(currentPosition, true);
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = 0;

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = true;
    }

    public void ShowHighlights(IEnumerable<Vector3Int> cells) {
        if (availableTilemap == null)
            availableTilemap = FindHighlightTilemap();

        if (availableTilemap == null || highlightTile == null)
            return;

        ClearHighlights();
        availableTilemap.gameObject.SetActive(true);
        TilemapRenderer renderer = availableTilemap.GetComponent<TilemapRenderer>();
        if (renderer != null)
            renderer.enabled = true;
        foreach (Vector3Int cell in cells) {
            availableTilemap.SetTile(cell, highlightTile);
            BoardLook.PaintCell(availableTilemap, cell, BoardLook.MoveHighlight);
        }
        availableTilemap.RefreshAllTiles();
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
        availableTilemap.gameObject.SetActive(true);
        TilemapRenderer renderer = availableTilemap.GetComponent<TilemapRenderer>();
        if (renderer != null)
            renderer.enabled = true;

        foreach (HexTile tile in hexBoard.Tiles) {
            if (!IsMoveValid(tile.position))
                continue;
            availableTilemap.SetTile(tile.position, highlightTile);
            BoardLook.PaintCell(availableTilemap, tile.position, BoardLook.MoveHighlight);
        }

        availableTilemap.RefreshAllTiles();
    }


    public void ClearHighlights() {
        if (availableTilemap == null)
            return;

        availableTilemap.ClearAllTiles();
        availableTilemap.RefreshAllTiles();
        TilemapRenderer renderer = availableTilemap.GetComponent<TilemapRenderer>();
        if (renderer != null)
            renderer.enabled = false;
    }

    Tilemap FindHighlightTilemap() {
        if (string.IsNullOrEmpty(highlightTilemapName))
            return null;

        Tilemap[] maps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
        for (int i = 0; i < maps.Length; i++) {
            if (maps[i] != null && maps[i].name == highlightTilemapName)
                return maps[i];
        }

        return null;
    }
}
