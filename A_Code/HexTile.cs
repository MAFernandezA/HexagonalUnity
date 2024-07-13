using UnityEngine;

public class HexTile : MonoBehaviour {
    public Vector3Int position;
    public bool isOccupied;
    public int tilenumber;

    public void Initialize(Vector3Int pos, int number) {
        position = pos;
        isOccupied = false;
        tilenumber = number;
        // Debug.Log($"HexTile {tilenumber} initialized at position {position}");
    }

    public void SetOccupied(bool occupied) {
        isOccupied = occupied;
    }
}