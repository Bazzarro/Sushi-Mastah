using UnityEngine;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactionRadius = 1.8f;

    private readonly Collider[] nearby = new Collider[32];
    private PlayerInventory inventory;
    private IInteractable current;
    private MonoBehaviour currentBehaviour;

    public string CurrentPrompt => current != null ? current.GetPrompt(inventory) : string.Empty;
    public bool HasTarget => current != null;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    private void Update()
    {
        current = FindClosestInteractable(out currentBehaviour);

        if (Input.GetKeyDown(KeyCode.Q))
            inventory.DiscardLast();

        if (current == null || !Input.GetKeyDown(KeyCode.E))
            return;

        string promptBeforeInteraction = current.GetPrompt(inventory);
        current.Interact(inventory);
        TryFocusCamera(promptBeforeInteraction, currentBehaviour);
    }

    private void TryFocusCamera(string prompt, MonoBehaviour behaviour)
    {
        if (behaviour == null || string.IsNullOrEmpty(prompt) || !prompt.StartsWith("E -"))
            return;

        float focusDuration;
        if (behaviour is CuttingStation)
            focusDuration = 1.0f;
        else if (behaviour is RiceCookerStation)
            focusDuration = 1.0f;
        else if (behaviour is AssemblyStation)
            focusDuration = 1.15f;
        else
            return;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        TopDownCameraFollow follow = camera.GetComponent<TopDownCameraFollow>();
        if (follow != null)
            follow.FocusOnStation(behaviour.transform, focusDuration);
    }

    private IInteractable FindClosestInteractable(out MonoBehaviour bestBehaviour)
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactionRadius, nearby);
        float bestDistance = float.MaxValue;
        IInteractable best = null;
        bestBehaviour = null;

        for (int i = 0; i < count; i++)
        {
            MonoBehaviour[] behaviours = nearby[i].GetComponentsInParent<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (!(behaviour is IInteractable interactable))
                    continue;

                float distance = (nearby[i].ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                best = interactable;
                bestBehaviour = behaviour;
            }
        }

        return best;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.7f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
