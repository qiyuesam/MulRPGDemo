using System;
using UnityEngine;
using UnityEngine.Rendering;

internal static class AttackHitboxDebug
{
    private const float DisplaySeconds = 1.5f;
    private const int ArcSegments = 48;
    private static Material lineMaterial;

    internal static bool Enabled { get; } = Debug.isDebugBuild ||
        Array.IndexOf(Environment.GetCommandLineArgs(), "-attack-hitboxes") >= 0;

    internal static void DrawPlayer(Vector3 center, Vector3 direction, float radius, float facingDot,
        bool hasTarget, Vector3 target, int healthLost)
    {
        GameObject root = CreateDisplay("Player attack hitbox");
        if (root == null)
            return;

        Color result = ResultColor(hasTarget, healthLost);
        // The query is spherical. The separate horizontal arc shows which
        // target directions pass the facing filter.
        DrawArc(root, center, Vector3.forward, Vector3.up, radius, 360f, result);
        DrawArc(root, center, Vector3.up, Vector3.right, radius, 360f, result);
        DrawArc(root, center, Vector3.up, Vector3.forward, radius, 360f, result);

        Vector3 facingCenter = center + Vector3.up * 0.05f;
        float halfAngle = Mathf.Acos(Mathf.Clamp(facingDot, -1f, 1f)) * Mathf.Rad2Deg;
        DrawArc(root, facingCenter, direction, Vector3.up, radius, 2f * halfAngle, Color.cyan);
        DrawLine(root, Color.cyan, facingCenter, facingCenter + direction * radius);
        if (hasTarget)
            DrawLine(root, result, facingCenter, target + Vector3.up * 0.05f);
    }

    internal static void DrawEnemy(EnemyState zone, bool hasTarget, int healthLost)
    {
        GameObject root = CreateDisplay("Enemy attack hitbox");
        if (root == null)
            return;

        Color result = ResultColor(hasTarget, healthLost);
        bool cone = zone.Shape == EnemyAttackShape.Cone;
        Vector3 forward = cone ? zone.Direction : Vector3.forward;
        float angle = cone ? zone.Angle : 360f;
        Vector3 height = Vector3.up * EnemyCombatant.AttackHalfHeight;
        Vector3 bottom = zone.Center - height;
        Vector3 top = zone.Center + height;
        DrawArc(root, bottom, forward, Vector3.up, zone.Radius, angle, result);
        DrawArc(root, top, forward, Vector3.up, zone.Radius, angle, result);
        DrawArc(root, zone.Center + Vector3.up * 0.05f, forward, Vector3.up, zone.Radius, angle, result);
        if (cone)
        {
            DrawLine(root, result, bottom, top);
            DrawUpright(root, result, bottom, top, forward, zone.Radius, -angle * 0.5f);
            DrawUpright(root, result, bottom, top, forward, zone.Radius, angle * 0.5f);
        }
        else
        {
            for (int i = 0; i < 4; i++)
                DrawUpright(root, result, bottom, top, forward, zone.Radius, i * 90f);
        }
    }

    private static GameObject CreateDisplay(string objectName)
    {
        if (!Enabled || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return null;
        if (lineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                return null;
            lineMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        var root = new GameObject(objectName);
        UnityEngine.Object.Destroy(root, DisplaySeconds);
        return root;
    }

    private static Color ResultColor(bool hasTarget, int healthLost)
    {
        if (healthLost > 0)
            return new Color(0.25f, 1f, 0.2f);
        return hasTarget ? Color.yellow : new Color(1f, 0.23f, 0.16f);
    }

    private static void DrawUpright(GameObject root, Color color, Vector3 bottom, Vector3 top,
        Vector3 forward, float radius, float angle)
    {
        Vector3 offset = Quaternion.AngleAxis(angle, Vector3.up) * forward * radius;
        DrawLine(root, color, bottom + offset, top + offset);
    }

    private static void DrawArc(GameObject root, Vector3 center, Vector3 forward, Vector3 axis,
        float radius, float angle, Color color)
    {
        bool sector = angle < 360f;
        int first = sector ? 1 : 0;
        var points = new Vector3[ArcSegments + 1 + first * 2];
        if (sector)
            points[0] = points[points.Length - 1] = center;
        for (int i = 0; i <= ArcSegments; i++)
        {
            float rotation = angle * (i / (float)ArcSegments - 0.5f);
            points[first + i] = center + Quaternion.AngleAxis(rotation, axis) * forward * radius;
        }
        DrawLine(root, color, points);
    }

    private static void DrawLine(GameObject root, Color color, params Vector3[] points)
    {
        var child = new GameObject("Outline");
        child.transform.SetParent(root.transform, false);
        var line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.startColor = line.endColor = color;
        line.widthMultiplier = 0.045f;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
    }
}
