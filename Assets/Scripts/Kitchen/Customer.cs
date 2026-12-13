using UnityEngine;

// A waiting customer. Created by Requests when a new order comes in.
// PlayerInteractor picks this up like any station, so walking close shows the prompt
// at the bottom of the screen (KitchenHUD's prompt panel) and E hands over the roll.
public class Customer : MonoBehaviour, IInteractable
{
    private Requests requests;
    private Requests.Order order;

    public Requests.Order Order => order;

    public void Init(Requests requests, Requests.Order order)
    {
        this.requests = requests;
        this.order = order;
    }

    public string GetPrompt(PlayerInventory inventory)
    {
        if (requests != null && requests.HasPreparedRoll(order.roll))
            return "E - hand order to customer";

        return $"{order.customer} is waiting for a {order.roll.ToLowerInvariant()}";
    }

    public void Interact(PlayerInventory inventory)
    {
        if (requests == null || order == null)
            return;

        if (!requests.TryServe(order))
        {
            inventory.SetStatus($"make a {order.roll.ToLowerInvariant()} for {order.customer} first");
            return;
        }

        // TryServe removes the order and destroys this customer.
        inventory.SetStatus($"served {order.customer} a {order.roll.ToLowerInvariant()}!");
    }
}