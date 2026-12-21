using HexCombat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pausa de combate: continuar, guía, ajustes o volver al inicio.
public class CombatPause : MonoBehaviour {
    enum ScreenId {
        Closed,
        Pause,
        Guide,
        Settings
    }

    readonly MenuUi ui = new MenuUi();
    GuideBook guide;
    SettingsPanel settings;
    RectTransform root;
    ScreenId screen = ScreenId.Closed;
    CombatSession session;

    public bool IsOpen {
        get { return screen != ScreenId.Closed; }
    }

    public void Build(CombatSession owner) {
        session = owner;
        ui.Ensure();
        guide = new GuideBook(ui);
        settings = new SettingsPanel(ui);

        var canvasObject = new GameObject("CombatPause");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasObject.GetComponent<RectTransform>();
        root.gameObject.SetActive(false);
    }

    void Update() {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) {
            if (screen == ScreenId.Closed)
                OpenPause();
            else if (screen == ScreenId.Pause)
                Close();
            else
                OpenPause();
        }

        if (!IsOpen)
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

        if (ui.Click(pointer) && IsOpen)
            Show(screen);
    }

    public void OpenPause() {
        Time.timeScale = 0f;
        Show(ScreenId.Pause);
    }

    public void Close() {
        screen = ScreenId.Closed;
        ui.ClearHits();
        if (root != null)
            root.gameObject.SetActive(false);
        Time.timeScale = 1f;
        GameAudio.Ensure().PlayBack();
    }

    void Show(ScreenId next) {
        screen = next;
        ui.ClearHits();
        root.gameObject.SetActive(true);
        for (int i = root.childCount - 1; i >= 0; i--)
            DestroyImmediate(root.GetChild(i).gameObject);

        ui.Panel(root, "Shade", new Color(0.03f, 0.04f, 0.06f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        if (screen == ScreenId.Pause)
            DrawPause();
        else if (screen == ScreenId.Guide) {
            DrawNav();
            guide.Draw(root, new Vector2(120f, -96f));
        } else if (screen == ScreenId.Settings) {
            DrawNav();
            settings.Draw(root, new Vector2(530f, -140f));
        }
    }

    void DrawNav() {
        RectTransform bar = ui.Panel(root, "Nav", new Color(0.07f, 0.08f, 0.11f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), Vector2.zero);
        ui.Button(bar, "Pausa", new Vector2(24f, -12f), new Vector2(160f, 48f), OpenPause, new Color(0.16f, 0.18f, 0.22f, 1f));
        ui.Button(bar, "Guía", new Vector2(200f, -12f), new Vector2(160f, 48f), () => Show(ScreenId.Guide), new Color(0.16f, 0.18f, 0.22f, 1f));
        ui.Button(bar, "Ajustes", new Vector2(376f, -12f), new Vector2(160f, 48f), () => Show(ScreenId.Settings), new Color(0.16f, 0.18f, 0.22f, 1f));
        ui.Button(bar, "Continuar", new Vector2(1680f, -12f), new Vector2(200f, 48f), Close, new Color(0.22f, 0.42f, 0.30f, 1f));
    }

    void DrawPause() {
        RectTransform panel = ui.Box(root, "Pause", new Color(0.08f, 0.09f, 0.12f, 0.98f), new Vector2(760f, -220f), new Vector2(400f, 520f));
        Text title = ui.Label(panel, "Title", 32, TextAnchor.UpperCenter);
        MenuUi.Place(title.rectTransform, new Vector2(20f, -24f), new Vector2(360f, 48f));
        title.text = "Pausa";
        ui.Button(panel, "Continuar", new Vector2(40f, -100f), new Vector2(320f, 56f), Close, new Color(0.22f, 0.42f, 0.30f, 1f));
        ui.Button(panel, "Guía", new Vector2(40f, -172f), new Vector2(320f, 56f), () => Show(ScreenId.Guide), new Color(0.18f, 0.24f, 0.34f, 1f));
        ui.Button(panel, "Ajustes", new Vector2(40f, -244f), new Vector2(320f, 56f), () => Show(ScreenId.Settings), new Color(0.18f, 0.20f, 0.26f, 1f));
        ui.Button(panel, "Menú principal", new Vector2(40f, -316f), new Vector2(320f, 56f), LeaveMatch, new Color(0.28f, 0.16f, 0.16f, 1f));
    }

    void LeaveMatch() {
        Time.timeScale = 1f;
        if (session != null)
            session.ContinueToMenu();
    }
}
