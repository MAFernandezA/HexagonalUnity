using UnityEngine;
using HexCombat;

public class HexTile : MonoBehaviour {
    public Vector3Int position;
    public bool isOccupied;
    public int tileNumber;
    public BoardZone zone = BoardZone.Unknown;

    public void Initialize(Vector3Int pos, int number) {
        position = pos;
        isOccupied = false;
        tileNumber = number;
        // Debug.Log($"HexTile {tilenumber} initialized at position {position}");
    }

    public void SetOccupied(bool occupied) {
        isOccupied = occupied;
    }
}
