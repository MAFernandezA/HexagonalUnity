using UnityEngine;
using UnityEngine.SceneManagement;
using HexCombat;

public class GameManager : MonoBehaviour {
    public GameObject hexPiecePrefab;
    private static HexBoard hexBoard;

    void Start() {
        if (!MatchSetup.Ready) {
            SceneManager.LoadScene("Menu");
            return;
        }

        hexBoard = FindFirstObjectByType<HexBoard>();
        if (hexBoard == null) {
            Debug.LogError("No se encontró un HexBoard en la escena.");
            return;
        }

        FitCamera(hexBoard);
        CombatSession session = gameObject.AddComponent<CombatSession>();
        session.Begin(hexBoard, hexPiecePrefab);
    }

    static void FitCamera(HexBoard board) {
        Camera camera = Camera.main;
        if (camera == null || board == null || board.tilemap == null)
            return;

        Bounds bounds = board.tilemap.localBounds;
        float padX = 5.2f;
        float padY = 3.3f;
        float vertical = bounds.extents.y + padY;
        float horizontal = (bounds.extents.x + padX) / Mathf.Max(0.1f, camera.aspect);
        camera.orthographicSize = Mathf.Max(5f, vertical, horizontal);
        Vector3 center = bounds.center;
        camera.transform.position = new Vector3(center.x, center.y, -10f);
    }
}