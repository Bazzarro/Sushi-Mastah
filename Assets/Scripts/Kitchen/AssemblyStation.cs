using System.Collections;
using UnityEngine;

public class AssemblyStation : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform handPoint;
    private GameObject completedRollVisual;
    private string rollWaitingOnCounter = "";
    private string heldRoll = "";

    public string GetPrompt(PlayerInventory inventory)
    {
        string roll = inventory.GetCraftableRollName();
        if (!string.IsNullOrEmpty(roll))
            return $"E - assemble {roll}";

        return "need a complete recipe to assemble";
    }

    public void Interact(PlayerInventory inventory)
    {
        // First interaction: pick up sushi already made on the counter.
        if (!string.IsNullOrEmpty(rollWaitingOnCounter))
        {
            if (handPoint == null)
            {
                inventory.SetStatus("assign a hand point to the assembly station");
                return;
            }

            completedRollVisual.transform.SetParent(handPoint, false);
            completedRollVisual.transform.localPosition = Vector3.zero;
            completedRollVisual.transform.localRotation = Quaternion.identity;
            completedRollVisual.transform.localScale = Vector3.one * 0.5f;

            inventory.SetHeldSushiVisual(completedRollVisual);

            Requests requests = FindAnyObjectByType<Requests>();
            if (requests != null)
                requests.AddPreparedRoll(rollWaitingOnCounter);

            inventory.SetStatus($"picked up a {rollWaitingOnCounter}");
            AudioManager.Instance?.PlayGetIngredient();
            rollWaitingOnCounter = "";
            completedRollVisual = null;
            return;
        }

        // Second interaction: assemble sushi and leave it on the counter.
        if (!inventory.TryMakeRoll(out string rollName))
            return;

        rollWaitingOnCounter = rollName;
        ShowCompletedRoll(rollName);
        inventory.SetStatus($"made a {rollName}! pick it up from the counter");
        AudioManager.Instance?.PlayGetIngredient();
    }

    public bool HasHeldRoll()
    {
        return !string.IsNullOrEmpty(heldRoll);
    }

    public void SetHeldRoll(string rollName)
    {
        heldRoll = rollName;
    }

    public string GetHeldRoll()
    {
        return heldRoll;
    }

    private void ShowCompletedRoll(string rollName)
    {
        if (completedRollVisual != null)
            Destroy(completedRollVisual);

        completedRollVisual = new GameObject("Completed " + rollName);
        completedRollVisual.transform.SetParent(transform, false);
        completedRollVisual.transform.localPosition = new Vector3(0f, 0.3f, 0f);

        GameObject rice = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rice.name = "Rice";
        rice.transform.SetParent(completedRollVisual.transform, false);
        rice.transform.localScale = new Vector3(0.44f, 0.12f, 0.44f);
        SetColor(rice, new Color(0.95f, 0.93f, 0.82f));
        RemoveCollider(rice);

        GameObject filling = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        filling.name = "Filling";
        filling.transform.SetParent(completedRollVisual.transform, false);
        filling.transform.localPosition = new Vector3(0f, 0.13f, 0f);
        filling.transform.localScale = new Vector3(0.27f, 0.08f, 0.27f);
        SetColor(filling, RollColor(rollName));
        RemoveCollider(filling);
    }

    private IEnumerator HideCompletedRoll()
    {
        yield return new WaitForSeconds(2.5f);

        if (completedRollVisual != null)
            Destroy(completedRollVisual);
    }

    private static Color RollColor(string rollName)
    {
        if (rollName.Contains("salmon"))
            return new Color(0.95f, 0.42f, 0.38f);
        if (rollName.Contains("tuna"))
            return new Color(0.72f, 0.18f, 0.25f);
        return new Color(1f, 0.58f, 0.35f);
    }

    private static void SetColor(GameObject obj, Color color)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material material = new Material(shader);
        material.color = color;
        renderer.material = material;
    }

    private static void RemoveCollider(GameObject obj)
    {
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);
    }
}
