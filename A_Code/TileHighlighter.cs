using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class TileHighlighter : MonoBehaviour {
    public string highlightTilemapName;  // Nombre del Tilemap a buscar
    public Tile highlightTile;
    public HexPiece hexPiece;

    private Tilemap availableTilemap;

    public Dictionary<int, List<int>> tileMovementRanges = new Dictionary<int, List<int>> {
        { 1,  new List<int> {4,5,2,8,9,10,6,3} },
        { 2,  new List<int> {1,5,6,3,4,9,10,11,7} },
        { 3,  new List<int> {2,6,7,1,5,10,11,12} },
        { 4,  new List<int> {8,9,5,1,13,14,10,6,2} },
        { 5,  new List<int> {1,4,9,10,6,2,8,13,14,15,11,7,3} },
        { 6,  new List<int> {2,5,10,11,7,3,1,4,9,14,15,16,17,12} },
        { 7,  new List<int> {3,6,11,12,2,5,10,15,16,17} },
        { 8,  new List<int> {13,9,4,18,14,10,5,1} },
        { 9,  new List<int> {4,8,13,14,10,5,18,19,15,11,6,2,1} },
        { 10, new List<int> {5,9,14,15,11,6,1,4,8,13,18,19,20,16,12,7,3,2} },
        { 11, new List<int> {6,10,15,16,12,7,2,5,9,14,19,20,21,17} },
        { 12, new List<int> {7,11,16,17,3,6,10,15,20,21,22} },
        { 13, new List<int> {8,18,14,9,23,19,15,10,5,4} },
        { 14, new List<int> {9,13,18,19,15,10,4,8,23,24,20,16,11,6,5} },
        { 15, new List<int> {10,14,19,20,16,5,9,13,18,23,24,25,21,17,12,7,6} },
        { 16, new List<int> {11,15,20,21,17,12,6,10,14,19,24,25,26,22,7} },
        { 17, new List<int> {12,16,21,22,7,11,15,20,25,26,27} },
        { 18, new List<int> {13,23,19,14,8,28,24,20,15,10,9} },
        { 19, new List<int> {14,18,23,24,20,15,9,13,28,29,25,21,16,11,10} },
        { 20, new List<int> {19,24,25,21,16,15,18,23,28,29,30,26,22,17,12,11,10,14} },
        { 21, new List<int> {16,20,25,26,22,17,11,15,19,24,29,30,31,27,12} },
        { 22, new List<int> {17,21,26,27,12,16,20,25,30,31} },
        { 23, new List<int> {18,28,24,19,13,32,29,25,20,15,14} },
        { 24, new List<int> {19,23,28,29,25,20,14,18,32,33,30,26,21,16,15} },
        { 25, new List<int> {20,24,29,30,26,21,15,19,23,28,32,33,34,31,27,22,17,16} },
        { 26, new List<int> {21,25,30,31,27,16,20,24,29,33,34,17} },
        { 27, new List<int> {22,26,31,17,21,25,30,34} },
        { 28, new List<int> {23,32,29,24,18,33,30,25,20,19} },
        { 29, new List<int> {24,28,32,33,30,25,19,23,34,31,26,21,20} },
        { 30, new List<int> {25,29,33,34,31,26,20,24,28,32,27,22,21} },
        { 31, new List<int> {26,30,34,27,21,25,29,33,22} },
        { 32, new List<int> {28,29,33,23,30,25,24} },
        { 33, new List<int> {29,32,34,30,24,28,31,26} },
        { 34, new List<int> {30,33,31,25,29,32,27,26} }
    };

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
    }

    private void Update() {
        if (hexPiece.isSelected) {
            /*
             TODO: 
             Si la ficha está seleccionada, usar un switch para determinar 
             los movimientos disponibles e iluminar esas casillas
             */
        }
    }

    public void HighlightTiles(List<Vector3Int> tilePositions) {
        ClearHighlights();
        foreach (Vector3Int pos in tilePositions) {
            availableTilemap.SetTile(pos, highlightTile);
        }
    }

    public void ClearHighlights() {
        availableTilemap.ClearAllTiles();
    }
}
