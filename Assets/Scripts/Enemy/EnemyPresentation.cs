using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(EnemyCombatant))]
public sealed class EnemyPresentation : MonoBehaviour
{
    [SerializeField] private Transform body;
    [SerializeField] private Material lineMaterial;
    [SerializeField] private float healthHeight = 2.2f;

    private EnemyCombatant enemy;
    private LineRenderer warning;
    private LineRenderer health;
    private LineRenderer healthBackground;
    private Quaternion standingRotation;
    private int lastHealth;
    private int drawnSequence = -1;
    private float flashUntil;

    private void Start()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            enabled = false;
            return;
        }
        enemy = GetComponent<EnemyCombatant>();
        standingRotation = body.localRotation;
        warning = MakeLine("攻击预警", new Color(1f, 0.42f, 0.08f), 0.11f);
        healthBackground = MakeLine("血条底", new Color(0.2f, 0.08f, 0.06f), 0.09f);
        health = MakeLine("血条", new Color(0.46f, 0.9f, 0.26f), 0.075f);
        healthBackground.positionCount = 2;
        health.positionCount = 2;
        lastHealth = enemy.State.Health;
    }

    private LineRenderer MakeLine(string label, Color color, float width)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        LineRenderer line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.startColor = color;
        line.endColor = color;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
        return line;
    }

    private void LateUpdate()
    {
        EnemyState state = enemy.State;
        if (lastHealth > state.Health)
            flashUntil = Time.time + 0.12f;
        lastHealth = state.Health;
        bool alive = state.Health > 0;
        float lean = alive ? (Time.time < flashUntil ? -12f : state.Action == EnemyAction.Windup ? 18f : 0f) : 80f;
        body.localRotation = Quaternion.Slerp(body.localRotation, standingRotation * Quaternion.Euler(lean, 0f, 0f),
            Mathf.Clamp01(Time.deltaTime * 16f));

        Camera camera = Camera.main;
        health.enabled = healthBackground.enabled = alive && camera != null;
        if (alive && camera != null)
        {
            Vector3 center = transform.position + Vector3.up * healthHeight;
            Vector3 across = camera.transform.right * 0.55f;
            Vector3 towardCamera = -camera.transform.forward * 0.02f;
            float ratio = state.Health / (float)enemy.Definition.maxHp;
            healthBackground.SetPosition(0, center - across);
            healthBackground.SetPosition(1, center + across);
            health.SetPosition(0, center - across + towardCamera);
            health.SetPosition(1, center + across * (2f * ratio - 1f) + towardCamera);
        }

        NetworkManager manager = NetworkManager.Singleton;
        uint tick = enemy.IsSpawned && !enemy.IsServer && manager != null
            ? (uint)Mathf.Max(0, manager.ServerTime.Tick)
            : NetworkTickClock.Instance != null ? NetworkTickClock.Instance.CurrentTick : 0u;
        warning.enabled = state.Action == EnemyAction.Windup && tick < state.EndTick;
        if (!warning.enabled)
        {
            drawnSequence = -1;
            return;
        }
        if (drawnSequence == state.Sequence)
            return;
        drawnSequence = state.Sequence;
        DrawWarning(state);
    }

    private void DrawWarning(EnemyState state)
    {
        const int segments = 36;
        bool cone = state.Shape == EnemyAttackShape.Cone;
        Vector3 center = state.Center;
        if (Physics.Raycast(center + Vector3.up * 2f, Vector3.down, out RaycastHit floor, 5f, 1,
            QueryTriggerInteraction.Ignore))
            center.y = floor.point.y;
        center += Vector3.up * 0.055f;
        float angle = cone ? state.Angle : 360f;
        Vector3 forward = cone ? state.Direction : Vector3.forward;
        warning.positionCount = segments + (cone ? 3 : 1);
        if (cone)
        {
            warning.SetPosition(0, center);
            warning.SetPosition(segments + 2, center);
        }
        for (int i = 0; i <= segments; i++)
        {
            float rotation = angle * (i / (float)segments - 0.5f);
            Vector3 point = Quaternion.Euler(0f, rotation, 0f) * forward * state.Radius;
            warning.SetPosition(i + (cone ? 1 : 0), center + point);
        }
    }
}
