using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HexCombat {
    // Número que aparece sobre la ficha cuando su barra pierde o recupera vida, y cae mientras se desvanece.
    public class FloatingCombatText : MonoBehaviour {
        const float Lifetime = 0.95f;
        const float FallPixels = 54f;
        readonly List<Popup> popups = new List<Popup>();
        RectTransform root;
        Font font;
        int stack;

        public void Build() {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            var canvasObject = new GameObject("FloatingCombatText");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            root = canvasObject.GetComponent<RectTransform>();
        }

        public void Show(Combatant fighter, int applied) {
            if (fighter == null || fighter.Piece == null || applied == 0 || root == null)
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            Vector3 world = fighter.Piece.transform.position + new Vector3(0f, 0.42f, 0f);
            Vector3 screen = camera.WorldToScreenPoint(world);
            if (screen.z < 0f)
                return;

            var popupObject = new GameObject(applied < 0 ? "Daño" : "Curación");
            popupObject.transform.SetParent(root, false);
            Text text = popupObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = applied < 0 ? BoardLook.DamageText : BoardLook.HealText;
            text.text = applied < 0 ? (-applied).ToString() : "+" + applied;
            Outline outline = popupObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.05f, 0.07f, 0.92f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);

            RectTransform rect = text.rectTransform;
            rect.sizeDelta = new Vector2(90f, 36f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            float side = (stack % 3 - 1) * 16f;
            stack++;
            local += new Vector2(side, 8f);
            rect.anchoredPosition = local;

            popups.Add(new Popup {
                Rect = rect,
                Text = text,
                Outline = outline,
                Start = local,
                Age = 0f,
                Color = text.color
            });
        }

        void Update() {
            for (int i = popups.Count - 1; i >= 0; i--) {
                Popup popup = popups[i];
                if (popup.Rect == null) {
                    popups.RemoveAt(i);
                    continue;
                }

                popup.Age += Time.deltaTime;
                float t = Mathf.Clamp01(popup.Age / Lifetime);
                popup.Rect.anchoredPosition = popup.Start + new Vector2(0f, -FallPixels * t);
                float alpha = t < 0.45f ? 1f : 1f - (t - 0.45f) / 0.55f;
                Color color = popup.Color;
                color.a = alpha;
                popup.Text.color = color;
                Color edge = popup.Outline.effectColor;
                edge.a = 0.92f * alpha;
                popup.Outline.effectColor = edge;
                popups[i] = popup;

                if (popup.Age < Lifetime)
                    continue;

                Destroy(popup.Rect.gameObject);
                popups.RemoveAt(i);
            }
        }

        struct Popup {
            public RectTransform Rect;
            public Text Text;
            public Outline Outline;
            public Vector2 Start;
            public float Age;
            public Color Color;
        }
    }
}
