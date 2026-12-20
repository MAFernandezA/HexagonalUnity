using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Piezas comunes de los menús: paneles, textos, botones e ilustraciones.
public class MenuUi {
    public Font Font;
    public Sprite Quad;
    public readonly List<MenuHit> Hits = new List<MenuHit>();
    MenuHit hovered;

    public void Ensure() {
        if (Font == null) {
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Font == null)
                Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        if (Quad == null)
            Quad = WhiteQuad();
    }

    public void ClearHits() {
        Hits.Clear();
        hovered = null;
    }

    public RectTransform Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        Image image = child.AddComponent<Image>();
        image.sprite = Quad;
        image.color = color;
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    public RectTransform Box(Transform parent, string name, Color color, Vector2 position, Vector2 size) {
        RectTransform rect = Panel(parent, name, color, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    public Text Label(Transform parent, string name, int size, TextAnchor anchor) {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        Text text = child.AddComponent<Text>();
        text.font = Font;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(10f, 4f);
        rect.offsetMax = new Vector2(-10f, -4f);
        return text;
    }

    public RectTransform Button(Transform parent, string caption, Vector2 position, Vector2 size, Action click, Color color) {
        RectTransform rect = Box(parent, caption, color, position, size);
        Text text = Label(rect, "Caption", size.y >= 52f ? 22 : 18, TextAnchor.MiddleCenter);
        text.text = caption;
        Hits.Add(new MenuHit { Rect = rect, Click = click, Image = rect.GetComponent<Image>(), BaseColor = color });
        return rect;
    }

    public RawImage Picture(Transform parent, string resource, Vector2 position, Vector2 size) {
        var child = new GameObject(resource);
        child.transform.SetParent(parent, false);
        RawImage image = child.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>(resource);
        image.color = Color.white;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return image;
    }

    public bool Click(Vector2 screen) {
        for (int i = Hits.Count - 1; i >= 0; i--) {
            if (Hits[i].Rect == null || !RectTransformUtility.RectangleContainsScreenPoint(Hits[i].Rect, screen, null))
                continue;
            if (Hits[i].Click != null)
                Hits[i].Click();
            return true;
        }

        return false;
    }

    public void Hover(Vector2 screen) {
        MenuHit next = null;
        for (int i = Hits.Count - 1; i >= 0; i--) {
            if (Hits[i].Rect != null && RectTransformUtility.RectangleContainsScreenPoint(Hits[i].Rect, screen, null)) {
                next = Hits[i];
                break;
            }
        }

        if (next == hovered)
            return;

        if (hovered != null && hovered.Image != null)
            hovered.Image.color = hovered.BaseColor;
        hovered = next;
        if (hovered != null && hovered.Image != null) {
            hovered.Image.color = Color.Lerp(hovered.BaseColor, Color.white, 0.18f);
            GameAudio.Ensure().PlayHover();
        }
    }

    public static void Place(RectTransform rect, Vector2 position, Vector2 size) {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static Sprite WhiteQuad() {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }

    public class MenuHit {
        public RectTransform Rect;
        public Action Click;
        public Image Image;
        public Color BaseColor;
    }
}
