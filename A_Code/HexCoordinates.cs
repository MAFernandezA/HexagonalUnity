using UnityEngine;

// El Grid de la escena usa Cell Layout Hexagon y Cell Swizzle XYZ.
// Unity guarda esas celdas en offset odd-r (pointy top): las filas con y impar
// están desplazadas media casilla en X. Sin ese desplazamiento, la distancia
// entre celdas no coincide con los hexágonos que se ven en el editor.
public static class HexCoordinates {
    static readonly Vector3Int[] EvenRowNeighborOffsets = {
        new Vector3Int(1, 0, 0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(-1, -1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(-1, 1, 0),
        new Vector3Int(0, 1, 0),
    };

    static readonly Vector3Int[] OddRowNeighborOffsets = {
        new Vector3Int(1, 0, 0),
        new Vector3Int(1, -1, 0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(1, 1, 0),
    };

    public static Vector3Int ToCube(Vector3Int offset) {
        int column = offset.x;
        int row = offset.y;
        int x = column - (row - (row & 1)) / 2;
        int z = row;
        int y = -x - z;
        return new Vector3Int(x, y, z);
    }

    public static int Distance(Vector3Int a, Vector3Int b) {
        Vector3Int delta = ToCube(a) - ToCube(b);
        return Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y), Mathf.Abs(delta.z));
    }

    public static Vector3Int[] NeighborOffsets(int row) {
        return (row & 1) == 0 ? EvenRowNeighborOffsets : OddRowNeighborOffsets;
    }
}
