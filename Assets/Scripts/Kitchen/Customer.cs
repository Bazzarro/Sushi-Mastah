using UnityEngine;

// A waiting customer. Created by Requests when a new order comes in.
public class Customer : MonoBehaviour, IInteractable
{
    private Requests requests;
    private Requests.Order order;
    private Animator animator; // Controls the customer's animations.
    public Requests.Order Order => order;

    public void Init(Requests requests, Requests.Order order)
    {
        this.requests = requests;
        this.order = order;
        // Finds the Animator attached to the customer model.
        animator = GetComponentInChildren<Animator>();
    }

    public string GetPrompt(PlayerInventory inventory)
    {
        if (requests != null && requests.HasPreparedRolls())
            return "E - serve customer";

        return $"{order.customer} is waiting for a {order.roll.ToLowerInvariant()}";
    }

    public void Interact(PlayerInventory inventory)
    {
        if (requests == null || order == null)
            return;

        if (!requests.TryServe(order))
        {
            inventory.SetStatus(
                $"make a {order.roll.ToLowerInvariant()} for {order.customer} first"
            );
            return;
        }

        inventory.SetStatus($"served {order.customer}!");
        inventory.ClearHeldSushiVisual();
    }

    // Plays the animation assigned to this customer type.
    public void PlayWrongOrderAnimation(string triggerName)
    {
        if (animator == null)
            return;

        // Make sure the trigger exists before trying to use it.
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == triggerName &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(triggerName);
                return;
            }
        }
    }
}