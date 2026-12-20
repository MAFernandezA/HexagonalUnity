using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using HexCombat;

public class HexBoard : MonoBehaviour {
    public Tilemap tilemap;
    public GameObject hexTilePrefab; // Prefab con el script HexTile
    private Dictionary<Vector3Int, HexTile> hexTiles = new Dictionary<Vector3Int, HexTile>();

    void Awake() {
        if (tilemap == null) {
            Debug.LogError("HexBoard no tiene un Tilemap asignado.");
            return;
        }

        if (hexTilePrefab == null) {
            Debug.LogError("HexBoard no tiene asignado el prefab de casilla.");
            return;
        }

        InitializeBoard();
    }

    void InitializeBoard() {
        int tileNumber = 1; // Inicializamos el número de tile

        foreach (Vector3Int pos in tilemap.cellBounds.allPositionsWithin) {
            if (!tilemap.HasTile(pos))
                continue;

            GameObject hexTileObj = Instantiate(hexTilePrefab, tilemap.CellToWorld(pos), Quaternion.identity);
            HexTile hexTile = hexTileObj.GetComponent<HexTile>();
            hexTile.Initialize(pos, tileNumber); // Inicializamos el hexTile con su número de tile
            tileNumber++; // Incrementamos el número de tile para el siguiente hexTile

            hexTiles.Add(pos, hexTile);
        }

        AssignZones();
        PaintNeutralZones();
    }

    // Zonas simétricas: el lado izquierdo es del Equipo 1, el derecho del Equipo 2 y el centro es neutral.
    void AssignZones() {
        if (hexTiles.Count == 0)
            return;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        foreach (HexTile tile in hexTiles.Values) {
            float x = tile.transform.position.x;
            if (x < minX)
                minX = x;
            if (x > maxX)
                maxX = x;
        }

        float span = maxX - minX;
        float teamBand = span * 0.28f;
        foreach (HexTile tile in hexTiles.Values) {
            float x = tile.transform.position.x;
            if (x <= minX + teamBand)
                tile.zone = BoardZone.Team1;
            else if (x >= maxX - teamBand)
                tile.zone = BoardZone.Team2;
            else
                tile.zone = BoardZone.Neutral;
        }
    }

    // El sprite neutral es verde. Se sustituye por un gris claro con la misma silueta.
    void PaintNeutralZones() {
        if (tilemap == null)
            return;

        Sprite source = null;
        foreach (HexTile tile in hexTiles.Values) {
            source = tilemap.GetSprite(tile.position);
            if (source != null)
                break;
        }

        if (source == null)
            return;

        Tile neutral = ScriptableObject.CreateInstance<Tile>();
        neutral.sprite = RecolorHex(source, BoardLook.NeutralFill, BoardLook.NeutralEdge);
        neutral.color = Color.white;
        neutral.colliderType = Tile.ColliderType.Sprite;

        foreach (HexTile tile in hexTiles.Values) {
            Sprite current = tilemap.GetSprite(tile.position);
            bool greenNeutral = current != null && current.name.Contains("FlatHexTilesSheet_15");
            if (tile.zone != BoardZone.Neutral && !greenNeutral)
                continue;
            tilemap.SetTile(tile.position, neutral);
        }
    }

    static Sprite RecolorHex(Sprite source, Color fill, Color edge) {
        Texture2D atlas = source.texture;
        Rect rect = source.textureRect;
        int width = Mathf.Max(1, Mathf.RoundToInt(rect.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(rect.height));
        Color[] pixels = ReadSpritePixels(atlas, rect, width, height);
        if (pixels == null)
            pixels = HexPixels(width, height);

        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                int index = y * width + x;
                if (pixels[index].a < 0.08f) {
                    pixels[index] = Color.clear;
                    continue;
                }

                bool border = pixels[index].a < 0.92f || TouchesClear(pixels, width, height, x, y);
                Color painted = border ? edge : fill;
                painted.a = pixels[index].a;
                pixels[index] = painted;
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels(pixels);
        texture.Apply();
        Vector2 pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, source.pixelsPerUnit);
    }

    static Color[] ReadSpritePixels(Texture2D atlas, Rect rect, int width, int height) {
        if (atlas == null)
            return null;

        RenderTexture target = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(atlas, target);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        var full = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false);
        full.ReadPixels(new Rect(0f, 0f, atlas.width, atlas.height), 0, 0);
        full.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);

        int x = Mathf.Clamp(Mathf.RoundToInt(rect.x), 0, Mathf.Max(0, atlas.width - width));
        int y = Mathf.Clamp(Mathf.RoundToInt(rect.y), 0, Mathf.Max(0, atlas.height - height));
        Color[] pixels = full.GetPixels(x, y, width, height);
        UnityEngine.Object.Destroy(full);
        return pixels;
    }

    static bool TouchesClear(Color[] pixels, int width, int height, int x, int y) {
        for (int oy = -1; oy <= 1; oy++) {
            for (int ox = -1; ox <= 1; ox++) {
                if (ox == 0 && oy == 0)
                    continue;
                int nx = x + ox;
                int ny = y + oy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                    return true;
                if (pixels[ny * width + nx].a < 0.08f)
                    return true;
            }
        }

        return false;
    }

    static Color[] HexPixels(int width, int height) {
        var pixels = new Color[width * height];
        float cx = (width - 1) * 0.5f;
        float cy = (height - 1) * 0.5f;
        float rx = width * 0.48f;
        float ry = height * 0.48f;
        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                float nx = Mathf.Abs(x - cx) / rx;
                float ny = Mathf.Abs(y - cy) / ry;
                bool inside = ny <= 1f && nx <= 0.866f && ny + nx * 0.5f <= 1f;
                pixels[y * width + x] = inside ? Color.white : Color.clear;
            }
        }

        return pixels;
    }

    public HexTile GetHexTile(Vector3Int pos) {
        Vector3Int adjustedPos = new Vector3Int(pos.x, pos.y, 0);
        if (hexTiles.ContainsKey(adjustedPos))
            return hexTiles[adjustedPos];
        return null;
    }
    
    public HexTile GetHexTile(int tileNumber) {
        foreach (var tile in hexTiles.Values) {
            if (tile.tileNumber == tileNumber) {
                return tile;
            }
        }
        return null;
    }
    
    public Vector3Int GetTilePosition(int tileNumber) {
        HexTile tile = GetHexTile(tileNumber);
        return tile != null ? tile.position : Vector3Int.zero;
    }

    public IEnumerable<HexTile> Tiles {
        get { return hexTiles.Values; }
    }



    public IEnumerable<Vector3Int> Neighbors(Vector3Int cell) {
        foreach (Vector3Int offset in HexCoordinates.NeighborOffsets(cell.y)) {
            Vector3Int next = new Vector3Int(cell.x + offset.x, cell.y + offset.y, 0);
            if (GetHexTile(next) != null)
                yield return next;
        }
    }

    public bool IsTileAvailable(Vector3Int pos) {
        HexTile hexTile = GetHexTile(pos);
        return hexTile != null && !hexTile.isOccupied;
    }

    public void SetOccupied(Vector3Int pos, bool occupied) {
        HexTile hexTile = GetHexTile(pos);
        if (hexTile != null) {
            hexTile.SetOccupied(occupied);
        }
    }
}