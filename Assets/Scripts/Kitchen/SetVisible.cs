using UnityEngine;

public class SetVisible : MonoBehaviour
{
    [Tooltip("Drag the Player here, or leave empty to auto-find by the 'Player' tag.")]
    [SerializeField] private Transform player;
    [SerializeField] private float renderDistance = 20f;
    [SerializeField] private bool hideWhenFar = true;

    private MeshRenderer meshRenderer;
    private float sqrRenderDistance;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        sqrRenderDistance = renderDistance * renderDistance;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }
    }

    private void Update()
    {
        if (player == null || meshRenderer == null) return;

        float sqrDistance = (player.position - transform.position).sqrMagnitude;
        bool isWithinRange = sqrDistance <= sqrRenderDistance;

        if (isWithinRange && !meshRenderer.enabled)
        {
            meshRenderer.enabled = true;
        }
        else if (!isWithinRange && hideWhenFar && meshRenderer.enabled)
        {
            meshRenderer.enabled = false;
        }
    }

    // Draws a wireframe sphere in the Scene view to visualize the trigger distance
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, renderDistance);
    }
}
