using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public static class BoardInput {
    public static bool TryGetMouseWorld(out Vector3 worldPoint) {
        worldPoint = default;

        Mouse mouse = Mouse.current;
        Camera camera = Camera.main;
        if (mouse == null || camera == null)
            return false;

        Vector2 screen = mouse.position.ReadValue();
        worldPoint = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
        worldPoint.z = 0f;
        return true;
    }

    public static int OverlapMouse(List<Collider2D> results) {
        if (!TryGetMouseWorld(out Vector3 worldPoint)) {
            results.Clear();
            return 0;
        }

        return Physics2D.OverlapPoint(worldPoint, ContactFilter2D.noFilter, results);
    }

    public static bool WasLeftPressed() {
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    public static bool WasRightPressed() {
        return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
    }
}
