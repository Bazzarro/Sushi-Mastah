using UnityEngine;

public class RiceCookerStation : MonoBehaviour, IInteractable
{
    [SerializeField] private float cookTime = 3f;

    private float timer;
    private bool cooking;
    private bool riceReady;
    private StationFeedback feedback;

    private void Awake()
    {
        feedback = StationFeedback.Create(transform, 0.75f);
    }

    private void Update()
    {
        if (!cooking)
            return;

        timer -= Time.deltaTime;
        if (timer > 0f)
            return;

        cooking = false;
        riceReady = true;
        timer = 0f;
        AudioManager.Instance?.StopTimedSFX();
        feedback?.ShowPersistent("READY!");
    }

    public string GetPrompt(PlayerInventory inventory)
    {
        if (riceReady)
            return "E - collect cooked rice";

        if (cooking)
            return $"rice cooking... {Mathf.CeilToInt(timer)}s";

        if (!inventory.Has(IngredientType.Rice, IngredientState.Raw))
            return "need raw rice";

        return "E - cook raw rice";
    }

    public void Interact(PlayerInventory inventory)
    {
        if (riceReady)
        {
            if (inventory.Add(new KitchenIngredient(IngredientType.Rice, IngredientState.Cooked)))
            {
                riceReady = false;
                inventory.SetStatus("collected cooked rice");
                AudioManager.Instance?.StopTimedSFX();
                AudioManager.Instance?.PlayGetIngredient();
                feedback?.Hide();
            }
            return;
        }

        if (cooking)
        {
            inventory.SetStatus("the rice is still cooking");
            return;
        }

        if (!inventory.Remove(IngredientType.Rice, IngredientState.Raw))
        {
            inventory.SetStatus("grab raw rice before using the cooker");
            return;
        }

        cooking = true;
        timer = cookTime;
        inventory.SetStatus("rice started cooking - come back when it is ready");
        feedback?.Hide();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayTimedSFX(AudioManager.Instance.cookRiceClip, cookTime, 0.96f, 1.04f);
    }
}
