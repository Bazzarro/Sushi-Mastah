using System.Collections;
using UnityEngine;

public class CuttingStation : MonoBehaviour, IInteractable
{
    [SerializeField] private float chopTime = 0.8f;

    private bool chopping;
    private bool choppedReady;
    private float remaining;
    private IngredientType choppedProtein;
    private StationFeedback feedback;

    private void Awake()
    {
        feedback = StationFeedback.Create(transform, 0.55f);
    }

    public string GetPrompt(PlayerInventory inventory)
    {
        if (choppedReady)
            return $"E - collect chopped {choppedProtein.ToString().ToLowerInvariant()}";

        if (chopping)
            return $"chopping... {Mathf.Max(0f, remaining):0.0}s";

        if (inventory.TryGetRawProtein(out IngredientType protein))
            return $"E - chop {protein.ToString().ToLowerInvariant()}";

        return "need raw salmon, tuna, or shrimp";
    }

    public void Interact(PlayerInventory inventory)
    {
        if (choppedReady)
        {
            CollectChoppedProtein(inventory);
            return;
        }

        if (chopping)
        {
            inventory.SetStatus("the cutting board is busy");
            return;
        }

        if (!inventory.TryGetRawProtein(out IngredientType protein))
        {
            inventory.SetStatus("grab raw salmon, tuna, or shrimp first");
            return;
        }

        if (!inventory.Remove(protein, IngredientState.Raw))
        {
            inventory.SetStatus("could not place the protein on the cutting board");
            return;
        }

        StartCoroutine(ChopRoutine(inventory, protein));
    }

    private IEnumerator ChopRoutine(PlayerInventory inventory, IngredientType protein)
    {
        chopping = true;
        choppedProtein = protein;
        remaining = chopTime;
        feedback?.Hide();
        inventory.SetStatus($"chopping {protein.ToString().ToLowerInvariant()}...");
        AudioManager.Instance?.PlayChop();

        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            yield return null;
        }

        chopping = false;
        choppedReady = true;
        remaining = 0f;
        inventory.SetStatus($"{protein.ToString().ToLowerInvariant()} is chopped - pick it up from the cutting board");
        feedback?.ShowPersistent("CHOPPED!");
    }

    private void CollectChoppedProtein(PlayerInventory inventory)
    {
        KitchenIngredient ingredient = new KitchenIngredient(choppedProtein, IngredientState.Chopped);
        if (!inventory.Add(ingredient))
        {
            inventory.SetStatus("your hands are full - chopped protein is still on the cutting board");
            return;
        }

        choppedReady = false;
        feedback?.Hide();
        inventory.SetStatus($"collected chopped {choppedProtein.ToString().ToLowerInvariant()}");
        AudioManager.Instance?.PlayGetIngredient();
    }
}
