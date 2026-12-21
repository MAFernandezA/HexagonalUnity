using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menú de inicio, navegación, guía y ajustes. La selección de equipos vive en DebugMatchSetup.
public class MenuController : MonoBehaviour {
    enum ScreenId {
        Home,
        Guide,
        Settings,
        Debug
    }

    readonly MenuUi ui = new MenuUi();
    GuideBook guide;
    SettingsPanel settings;
    RectTransform root;
    ScreenId screen = ScreenId.Home;
    DebugMatchSetup debug;

    void Start() {
        GameAudio.Ensure().PlayMenuMusic();
        Time.timeScale = 1f;
        ui.Ensure();
        guide = new GuideBook(ui);
        settings = new SettingsPanel(ui);
        BuildCanvas();
        Show(ScreenId.Home);
    }

    void Update() {
        if (screen == ScreenId.Debug)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        Vector2 pointer = mouse.position.ReadValue();
        ui.Hover(pointer);
        if (!mouse.leftButton.wasPressedThisFrame)
            return;

        if (screen == ScreenId.Settings && settings.TrySetFromClick(pointer)) {
            GameAudio.Ensure().PlayClick();
            Show(ScreenId.Settings);
            return;
        }

        if (ui.Click(pointer) && screen != ScreenId.Debug)
            Show(screen);
    }

    void BuildCanvas() {
        var canvasObject = new GameObject("MenuCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasObject.GetComponent<RectTransform>();
    }

    void Show(ScreenId next) {
        screen = next;
        ui.ClearHits();
        for (int i = root.childCount - 1; i >= 0; i--)
            DestroyImmediate(root.GetChild(i).gameObject);

        ui.Panel(root, "Backdrop", new Color(0.05f, 0.06f, 0.08f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        DrawNav();
        if (screen == ScreenId.Home)
            DrawHome();
        else if (screen == ScreenId.Guide)
            guide.Draw(root, new Vector2(120f, -96f));
        else if (screen == ScreenId.Settings)
            settings.Draw(root, new Vector2(530f, -140f));
    }

    void DrawNav() {
        RectTransform bar = ui.Panel(root, "Nav", new Color(0.07f, 0.08f, 0.11f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), Vector2.zero);
        Text brand = ui.Label(bar, "Brand", 22, TextAnchor.MiddleLeft);
        MenuUi.Place(brand.rectTransform, new Vector2(24f, -16f), new Vector2(240f, 40f));
        brand.text = "HexCombat";

        NavButton(bar, "Inicio", 280f, ScreenId.Home);
        NavButton(bar, "Jugar", 460f, ScreenId.Debug);
        NavButton(bar, "Guía", 640f, ScreenId.Guide);
        NavButton(bar, "Ajustes", 820f, ScreenId.Settings);
        ui.Button(bar, "Salir", new Vector2(1680f, -12f), new Vector2(180f, 48f), Quit, new Color(0.28f, 0.16f, 0.16f, 1f));
    }

    void NavButton(Transform bar, string caption, float x, ScreenId target) {
        bool selected = screen == target || (target == ScreenId.Debug && screen == ScreenId.Debug);
        Color color = selected ? new Color(0.72f, 0.58f, 0.18f, 1f) : new Color(0.16f, 0.18f, 0.22f, 1f);
        ui.Button(bar, caption, new Vector2(x, -12f), new Vector2(160f, 48f), () => Open(target), color);
    }

    void DrawHome() {
        ui.Picture(root, "Guide/hexcombat-cover", new Vector2(0f, -72f), new Vector2(1920f, 1008f));
        ui.Panel(root, "Shade", new Color(0.04f, 0.05f, 0.07f, 0.55f), Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -72f));

        Text title = ui.Label(root, "Title", 64, TextAnchor.UpperLeft);
        MenuUi.Place(title.rectTransform, new Vector2(96f, -180f), new Vector2(900f, 80f));
        title.text = "HexCombat";

        Text subtitle = ui.Label(root, "Subtitle", 24, TextAnchor.UpperLeft);
        MenuUi.Place(subtitle.rectTransform, new Vector2(100f, -268f), new Vector2(820f, 70f));
        subtitle.text = "Combate táctico por turnos sobre un tablero hexagonal.";

        ui.Button(root, "Jugar", new Vector2(100f, -380f), new Vector2(320f, 64f), () => Open(ScreenId.Debug), new Color(0.22f, 0.42f, 0.30f, 1f));
        ui.Button(root, "Guía", new Vector2(100f, -460f), new Vector2(320f, 64f), () => Open(ScreenId.Guide), new Color(0.18f, 0.24f, 0.34f, 1f));
        ui.Button(root, "Ajustes", new Vector2(100f, -540f), new Vector2(320f, 64f), () => Open(ScreenId.Settings), new Color(0.18f, 0.20f, 0.26f, 1f));
        ui.Button(root, "Salir", new Vector2(100f, -620f), new Vector2(320f, 64f), Quit, new Color(0.28f, 0.16f, 0.16f, 1f));

        Text note = ui.Label(root, "Note", 18, TextAnchor.UpperLeft);
        MenuUi.Place(note.rectTransform, new Vector2(100f, -710f), new Vector2(700f, 60f));
        note.text = "Jugar abre por ahora la configuración de depuración de clases y equipos.";
    }

    void Open(ScreenId next) {
        GameAudio.Ensure().PlayClick();
        if (next == ScreenId.Debug) {
            OpenDebug();
            return;
        }

        CloseDebug();
        Show(next);
    }

    void OpenDebug() {
        screen = ScreenId.Debug;
        if (root != null)
            root.gameObject.SetActive(false);
        if (debug == null) {
            var host = new GameObject("DebugMatchSetup");
            debug = host.AddComponent<DebugMatchSetup>();
            debug.Back = CloseDebugToHome;
        }

        debug.gameObject.SetActive(true);
    }

    void CloseDebugToHome() {
        CloseDebug();
        Show(ScreenId.Home);
    }

    void CloseDebug() {
        if (debug != null) {
            Destroy(debug.gameObject);
            debug = null;
        }

        if (root != null)
            root.gameObject.SetActive(true);
    }

    void Quit() {
        GameAudio.Ensure().PlayBack();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
