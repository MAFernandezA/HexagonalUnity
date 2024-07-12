using UnityEngine;

public class HexTile : MonoBehaviour {
    public Vector3Int position;
    public bool isOccupied;
    public int tilenumber;

    public void Initialize(Vector3Int pos) {
        position = pos;
        isOccupied = false;
    }

    public void SetOccupied(bool occupied) {
        isOccupied = occupied;
    }
}