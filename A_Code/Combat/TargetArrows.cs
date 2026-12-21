using UnityEngine;

namespace HexCombat {
    // Flecha roja sobre la ficha que actúa, apuntando a quien recibe la acción.
    // La de consecuencia apunta a quien recibe un daño que no era el objetivo elegido.
    public class TargetArrows : MonoBehaviour {
        Combatant primaryFrom;
        Combatant primaryTo;
        Combatant consequenceFrom;
        Combatant consequenceTo;
        SpriteRenderer primary;
        SpriteRenderer consequence;
        Sprite arrow;
        float hexStep = 1f;

        public void ShowPrimary(Combatant from, Combatant to, float step) {
            primaryFrom = from;
            primaryTo = to;
            if (step > 0f)
                hexStep = step;
            Place(ref primary, "TargetArrow", primaryFrom, primaryTo);
        }

        public void ShowConsequence(Combatant from, Combatant to, float step) {
            consequenceFrom = from;
            consequenceTo = to;
            if (step > 0f)
                hexStep = step;
            Place(ref consequence, "ConsequenceArrow", consequenceFrom, consequenceTo);
        }

        public void Clear() {
            primaryFrom = null;
            primaryTo = null;
            consequenceFrom = null;
            consequenceTo = null;
            Hide(primary);
            Hide(consequence);
        }

        void LateUpdate() {
            if (primaryFrom != null)
                Place(ref primary, "TargetArrow", primaryFrom, primaryTo);
            if (consequenceFrom != null)
                Place(ref consequence, "ConsequenceArrow", consequenceFrom, consequenceTo);
        }

        void Place(ref SpriteRenderer renderer, string objectName, Combatant from, Combatant to) {
            if (from == null || to == null || from.Piece == null || to.Piece == null || from == to) {
                Hide(renderer);
                return;
            }

            if (renderer == null)
                renderer = Create(objectName);

            Vector3 origin = from.Piece.transform.position;
            Vector3 aim = to.Piece.transform.position;
            Vector3 direction = aim - origin;
            direction.z = 0f;
            if (direction.sqrMagnitude < 0.0001f) {
                Hide(renderer);
                return;
            }

            direction.Normalize();
            origin += direction * (hexStep * 0.06f);
            origin.z = -1.25f;
            renderer.transform.position = origin;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            float width = arrow != null ? arrow.bounds.size.x : 1f;
            float scale = width > 0f ? (hexStep * 0.78f) / width : 1f;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.gameObject.SetActive(true);
        }

        SpriteRenderer Create(string objectName) {
            var arrowObject = new GameObject(objectName);
            arrowObject.transform.SetParent(transform, false);
            SpriteRenderer renderer = arrowObject.AddComponent<SpriteRenderer>();
            renderer.sprite = Arrow();
            renderer.color = BoardLook.TargetArrow;
            renderer.sortingOrder = 8;
            return renderer;
        }

        static void Hide(SpriteRenderer renderer) {
            if (renderer != null)
                renderer.gameObject.SetActive(false);
        }

        Sprite Arrow() {
            if (arrow != null)
                return arrow;

            const int width = 64;
            const int height = 40;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            float center = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    float shaft = Shaft(x, y, center);
                    float head = Head(x, y, center);
                    float cover = Mathf.Max(shaft, head);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, cover));
                }
            }

            texture.Apply();
            arrow = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 64f);
            return arrow;
        }

        static float Shaft(int x, int y, float center) {
            if (x < 4 || x > 36)
                return 0f;
            float distance = Mathf.Abs(y - center);
            return Mathf.Clamp01(8.2f - distance);
        }

        static float Head(int x, int y, float center) {
            if (x < 32 || x > 60)
                return 0f;
            float along = (x - 32) / 28f;
            float half = Mathf.Lerp(17.5f, 0.4f, along);
            float distance = Mathf.Abs(y - center);
            return Mathf.Clamp01(half - distance + 0.8f);
        }
    }
}
