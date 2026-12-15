using UnityEngine;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactionRadius = 1.8f;
    [SerializeField] private int interactionAnimationCount = 4;
    [SerializeField] private Animator animator;

    private readonly Collider[] nearby = new Collider[32];
    private PlayerInventory inventory;
    private IInteractable current;
    private MonoBehaviour currentBehaviour;
    private Vector3 currentTargetPoint;
    private int lastAnimationIndex = -1;

    private static readonly int InteractTriggerHash = Animator.StringToHash("Interact");
    private static readonly int InteractIndexHash = Animator.StringToHash("InteractIndex");

    public string CurrentPrompt => current != null ? current.GetPrompt(inventory) : string.Empty;
    public bool HasTarget => current != null;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
            animator = GetComponentInParent<Animator>();
    }

    private void Update()
    {
        current = FindClosestInteractable(out currentBehaviour, out currentTargetPoint);

        if (Input.GetKeyDown(KeyCode.Q))
            inventory.DiscardLast();

        if (current == null || !Input.GetKeyDown(KeyCode.E))
            return;

        string promptBeforeInteraction = current.GetPrompt(inventory);
        current.Interact(inventory);

        if (!string.IsNullOrEmpty(promptBeforeInteraction) && promptBeforeInteraction.StartsWith("E -"))
        {
            FaceTargetPoint(currentTargetPoint);
            PlayRandomInteractionAnimation();
            TryFocusCamera(promptBeforeInteraction, currentBehaviour);
        }
    }

    private void FaceTargetPoint(Vector3 targetPoint)
    {
        Vector3 direction = targetPoint - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void PlayRandomInteractionAnimation()
    {
        if (animator == null || interactionAnimationCount <= 0)
            return;

        int randomIndex = Random.Range(0, interactionAnimationCount);

        // Avoid repeating the exact same animation back-to-back when spamming E
        if (interactionAnimationCount > 1 && randomIndex == lastAnimationIndex)
        {
            randomIndex = (randomIndex + 1) % interactionAnimationCount;
        }
        lastAnimationIndex = randomIndex;

        // Clear any queued trigger before firing so each press overrides cleanly
        animator.ResetTrigger(InteractTriggerHash);
        animator.SetInteger(InteractIndexHash, randomIndex);
        animator.SetTrigger(InteractTriggerHash);
    }

    private void TryFocusCamera(string prompt, MonoBehaviour behaviour)
    {
        if (behaviour == null) return;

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

    private IInteractable FindClosestInteractable(out MonoBehaviour bestBehaviour, out Vector3 bestPoint)
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactionRadius, nearby);
        float bestDistance = float.MaxValue;
        IInteractable best = null;
        bestBehaviour = null;
        bestPoint = transform.position + transform.forward;

        for (int i = 0; i < count; i++)
        {
            MonoBehaviour[] behaviours = nearby[i].GetComponentsInParent<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (!(behaviour is IInteractable interactable))
                    continue;

                Vector3 closestPoint = nearby[i].ClosestPoint(transform.position);
                float distance = (closestPoint - transform.position).sqrMagnitude;
                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                best = interactable;
                bestBehaviour = behaviour;
                bestPoint = closestPoint;
            }
        }

        return best;
    }
}
