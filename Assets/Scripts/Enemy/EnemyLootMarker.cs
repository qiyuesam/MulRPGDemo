using UnityEngine;

public sealed class EnemyLootMarker : MonoBehaviour, IInteractable
{
    private EnemyLoot owner;
    private int birth;

    internal void Initialize(EnemyLoot loot, int spawnId)
    {
        owner = loot;
        birth = spawnId;
    }

    public bool CanInteract(GameObject interactor) =>
        owner != null && interactor == owner.gameObject &&
        (interactor.transform.position - transform.position).sqrMagnitude <= 9f;

    public void Interact(GameObject interactor)
    {
        if (CanInteract(interactor))
            owner.RequestClaim(birth);
    }

    private void OnGUI()
    {
        Camera camera = Camera.main;
        if (camera == null || owner == null || !CanInteract(owner.gameObject))
            return;
        Vector3 screen = camera.WorldToScreenPoint(transform.position + Vector3.up * 0.4f);
        if (screen.z > 0f)
            GUI.Box(new Rect(screen.x - 64f, Screen.height - screen.y - 25f, 128f, 25f), "E  领取个人掉落");
    }
}
