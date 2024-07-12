using UnityEngine;
using UnityEngine.Tilemaps;

public class TileHighlight : MonoBehaviour {
    public Tilemap hexTilemap;
    public Tilemap highlightTilemap;
    public Tile highlightTile;

    private Vector3Int previousMousePosition;

    void Update() {
        // Obtén la posición del mouse en la pantalla
        Vector3 mouseScreenPosition = Input.mousePosition;
        // Establece la distancia Z correcta del plano de la cámara al plano del mundo
        mouseScreenPosition.z = Camera.main.nearClipPlane;

        // Convierte la posición del mouse de la pantalla al mundo
        Vector3 worldPoint = Camera.main.ScreenToWorldPoint(mouseScreenPosition);
        
        // Ajusta la posición Z al plano del tilemap
        worldPoint.z = 0;

        // Convierte la posición del mundo a coordenadas de celda del tilemap
        Vector3Int cellPosition = hexTilemap.WorldToCell(worldPoint);

        if (cellPosition != previousMousePosition) {
            // Borra el resaltado anterior
            highlightTilemap.SetTile(previousMousePosition, null);

            // Establece el nuevo resaltado
            highlightTilemap.SetTile(cellPosition, highlightTile);

            // Almacena la posición actual para el próximo frame
            previousMousePosition = cellPosition;
        }
    }
}
