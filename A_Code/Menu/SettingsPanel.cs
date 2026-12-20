using UnityEngine;
using UnityEngine.UI;

// Ajustes de sonido. Cada barra se pulsa para fijar el volumen.
public class SettingsPanel {
    readonly MenuUi ui;
    readonly RectTransform[] bars = new RectTransform[3];

    public SettingsPanel(MenuUi ui) {
        this.ui = ui;
    }

    public void Draw(Transform parent, Vector2 origin) {
        GameAudio audio = GameAudio.Ensure();
        RectTransform panel = ui.Box(parent, "Settings", new Color(0.08f, 0.09f, 0.12f, 0.96f), origin, new Vector2(860f, 620f));
        Text title = ui.Label(panel, "Title", 30, TextAnchor.UpperLeft);
        MenuUi.Place(title.rectTransform, new Vector2(24f, -20f), new Vector2(800f, 42f));
        title.text = "Ajustes";

        Text hint = ui.Label(panel, "Hint", 18, TextAnchor.UpperLeft);
        MenuUi.Place(hint.rectTransform, new Vector2(24f, -68f), new Vector2(800f, 36f));
        hint.text = "Pulsa una barra para cambiar el volumen. El silencio corta música y efectos.";

        DrawBar(panel, 0, "Volumen general", audio.Master, new Vector2(36f, -140f));
        DrawBar(panel, 1, "Música", audio.Music, new Vector2(36f, -250f));
        DrawBar(panel, 2, "Efectos", audio.Sfx, new Vector2(36f, -360f));

        string muteCaption = audio.Muted ? "Silencio: activado" : "Silencio: desactivado";
        Color muteColor = audio.Muted ? new Color(0.46f, 0.22f, 0.20f, 1f) : new Color(0.18f, 0.28f, 0.24f, 1f);
        ui.Button(panel, muteCaption, new Vector2(36f, -470f), new Vector2(280f, 52f), () => audio.SetMuted(!audio.Muted), muteColor);
        ui.Button(panel, "Probar sonido", new Vector2(336f, -470f), new Vector2(220f, 52f), audio.PlayConfirm, new Color(0.20f, 0.28f, 0.38f, 1f));
    }

    public bool TrySetFromClick(Vector2 screen) {
        GameAudio audio = GameAudio.Ensure();
        for (int i = 0; i < bars.Length; i++) {
            if (bars[i] == null || !RectTransformUtility.RectangleContainsScreenPoint(bars[i], screen, null))
                continue;

            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(bars[i], screen, null, out local);
            float width = bars[i].rect.width;
            float value = width <= 0f ? 0f : Mathf.Clamp01((local.x - bars[i].rect.xMin) / width);
            if (i == 0)
                audio.SetMaster(value);
            else if (i == 1)
                audio.SetMusic(value);
            else
                audio.SetSfx(value);
            return true;
        }

        return false;
    }

    void DrawBar(Transform parent, int index, string caption, float value, Vector2 position) {
        Text label = ui.Label(parent, caption, 20, TextAnchor.MiddleLeft);
        MenuUi.Place(label.rectTransform, position, new Vector2(240f, 36f));
        label.text = caption + "  " + Mathf.RoundToInt(value * 100f) + "%";

        RectTransform track = ui.Box(parent, caption + "Bar", new Color(0.14f, 0.16f, 0.20f, 1f), position + new Vector2(260f, -8f), new Vector2(500f, 28f));
        bars[index] = track;
        RectTransform fill = ui.Panel(track, "Fill", new Color(0.72f, 0.58f, 0.18f, 1f), new Vector2(0f, 0f), new Vector2(value, 1f), Vector2.zero, Vector2.zero);
        fill.GetComponent<Image>().raycastTarget = false;
    }
}
