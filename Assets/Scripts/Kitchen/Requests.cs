using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Shows a "New Order" announcement on the left of the screen every orderInterval seconds
// and keeps a running "Current Orders" list underneath the inventory panel.
// Each new order also spawns a customer model on the left side of the kitchen. Rolls made at the
// Assembly Counter go into "Ready to serve"; walk up to the customer and press E to hand it over.
// Creates itself automatically in any scene that has a PlayerMovement, same as the prep stations.
public class Requests : MonoBehaviour
{
    [SerializeField] private float orderInterval = 20f;
    [SerializeField] private int fasterOrdersScore = 200;      // score above this: orders every fasterOrderInterval
    [SerializeField] private float fasterOrderInterval = 15f;
    [SerializeField] private int fastestOrdersScore = 300;     // score above this: orders every fastestOrderInterval
    [SerializeField] private float fastestOrderInterval = 10f;
    [SerializeField] private float firstOrderDelay = 5f;
    [SerializeField] private float announcementDuration = 4f;
    [SerializeField] private int maxOrders = 4; // 0 = no limit

    [Header("Score")]
    [SerializeField] private int startingScore = 100;
    [SerializeField] private float fastServeSeconds = 30f;  // served within this: +fastServePoints
    [SerializeField] private float patienceSeconds = 40f;   // served within this: +slowServePoints, after this the customer leaves
    [SerializeField] private int fastServePoints = 25;
    [SerializeField] private int slowServePoints = 10;
    [SerializeField] private int customerLeftPenalty = 25;
    [SerializeField] private float scoreChangeDisplaySeconds = 2f; // how long "+25" / "-25" shows next to the score
    [SerializeField] private int wrongOrderPenalty = 15;

    [Header("Customers (world space)")]
    /*
    [SerializeField] private Vector3 customerAreaStart = new Vector3(3.5f, 0f, 1.6f); // first customer spot
    [SerializeField] private Vector3 customerSpacing = new Vector3(0f, 0f, -1.0f);     // gap between customers
    */
    // Where customers first appear when entering the kitchen.
    [SerializeField] private Vector3 customerSpawnPoint = new Vector3(3.514803f, -0.7f, -7f);

    // Where the first customer stands near the cash register.
    [SerializeField] private Vector3 customerAreaStart = new Vector3(3.514803f, -0.7f, -3.714244f);

    // Distance between customers waiting in line.
    [SerializeField] private Vector3 customerSpacing = new Vector3(0f, 0f, -1.0f);
    [SerializeField] private Vector3 customerExitPoint = new Vector3(1f, -0.7f, -7f);

    // Customer walking speed.
    [SerializeField] private float customerWalkSpeed = 1.5f;
    [SerializeField] private float customerFacingYaw = 270f;                            // 270 = facing -X, toward the kitchen
    [SerializeField] private float customerScale = 1.5f;

    [Header("Customer Spawn Chances")]
    [SerializeField] private int patientSpawnChance = 34;
    [SerializeField] private int impatientSpawnChance = 33;
    [SerializeField] private int foodCriticSpawnChance = 33;

    private static readonly string[] RollNames = { "Shrimp Roll", "Salmon Roll", "Tuna Roll" };

    private static readonly string[] CustomerNames =
    {
        "Liam", "Maya", "Noah", "Elena", "Caleb", "Aria", "Julian", "Chloe", "Mateo", "Naomi",
        "Owen", "Lila", "Lucas", "Nora", "Ezra", "Hannah", "Leo", "Sofia", "Gabriel", "Claire",
        "Miles", "Stella", "Isaac", "Audrey", "Nathan", "Zara", "Theo", "Iris", "Adrian", "Ruby",
        "Xavier", "Evelyn", "Asher", "Camille", "Simon", "Tessa", "Roman", "Hazel", "Felix", "Cora"
    };

    // Model files (without .fbx). Loaded from Assets/Resources/Customers/ if you put them there,
    // otherwise (in the Editor only) straight from Assets/Models/.
    private static readonly string[] CustomerModels =
    {
        "character-female-b", "character-female-c", "character-male-d", "character-male-e"
    };
    private const string ResourcesFolder = "Customers";
    private const string EditorModelsFolder = "Assets/Models";

    // A class (not a struct) so the customer in the world and the list share the same order.
    public class Order
    {
        public string roll;
        public string customer;
        public float startTime;
        public int slot = -1;
        public GameObject customerObject;
        public CustomerType type; // The customer's personality type.
        public float patienceLimit; // How long this customer will wait before leaving.
        public int failurePenalty;  // Points lost if this customer leaves without being served.
        public int fastServeReward; // Points earned for serving this customer quickly.
        public int slowServeReward; // Points earned for serving this customer more slowly.
        public float fastServeLimit;  // The time limit for receiving the fast-service reward.
        public int wrongOrderPenalty; // Points lost if this customer receives the wrong roll.
        public bool leavesAfterWrongOrder; // Determines whether the customer leaves after receiving the wrong roll.
        public float patienceLossAfterWrongOrder; // How much patience is removed if the customer stays after a wrong roll.
        // Stores the animation trigger used by this customer type when they receive the wrong sushi.
        public string wrongOrderTrigger;

        public Order(string roll, string customer, float startTime)
        {
            this.roll = roll;
            this.customer = customer;
            this.startTime = startTime;
        }

        public float Elapsed => Time.time - startTime;

        // Whole seconds this order has been waiting.
        public int SecondsWaiting => Mathf.FloorToInt(Time.time - startTime);

        // Whole seconds remaining before this customer leaves.
        public int SecondsRemaining => Mathf.Max(0, Mathf.CeilToInt(patienceLimit - (Time.time - startTime)));

        public override string ToString() => $"{roll} ({customer})";
    }

    private readonly List<Order> currentOrders = new List<Order>();
    private readonly List<string> preparedRolls = new List<string>();
    private readonly List<bool> slotTaken = new List<bool>();
    private float nextOrderTimer;
    private float announcementTimer;
    private int lastTotalSeconds = -1;
    private int score;
    private int lastScoreChange;
    private float scoreChangeTimer;

    private const string ScoreUpColor = "#40FF60";
    private const string ScoreDownColor = TimerColor;

    private const string TimerColor = "#FF4040";

    private GameObject announcementPanel;
    private Text announcementText;
    private Text ordersText;

    public IReadOnlyList<Order> CurrentOrders => currentOrders;
    public int Score => score;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForScene()
    {
        if (UnityEngine.Object.FindAnyObjectByType<PlayerMovement>() == null)
            return;

        if (UnityEngine.Object.FindAnyObjectByType<Requests>() != null)
            return;

        new GameObject("Order Requests").AddComponent<Requests>();
    }

    // Recreate the orders system whenever the scene is reloaded (Start Over).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ListenForSceneReloads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CreateForScene();
    }

    private void Awake()
    {
        Build();
        score = startingScore;
        nextOrderTimer = firstOrderDelay;
        announcementPanel.SetActive(false);
        RefreshOrdersText();
    }

    private void Update()
    {
        // A higher score makes orders come in faster. If the interval just got shorter,
        // don't make the player wait out the old, longer countdown.
        float interval = CurrentOrderInterval();
        nextOrderTimer = Mathf.Min(nextOrderTimer, interval);

        nextOrderTimer -= Time.deltaTime;
        if (nextOrderTimer <= 0f)
        {
            nextOrderTimer += interval;
            AddRandomOrder();
        }

        if (announcementTimer > 0f)
        {
            announcementTimer -= Time.deltaTime;
            if (announcementTimer <= 0f)
                announcementPanel.SetActive(false);
        }

        // Customers who waited too long leave, and the score drops.
        for (int i = currentOrders.Count - 1; i >= 0; i--)
        {
            Order order = currentOrders[i];
            if (order.Elapsed > order.patienceLimit)
            {
                AddScore(-order.failurePenalty);
                RemoveOrder(order);
                ShowAnnouncement($"{order.customer} left! -{order.failurePenalty}");
                AudioManager.Instance?.PlayAngryCustomer();
            }
        }

        // Hide the "+25" / "-25" after a moment.
        if (scoreChangeTimer > 0f)
        {
            scoreChangeTimer -= Time.deltaTime;
            if (scoreChangeTimer <= 0f)
                RefreshOrdersText();
        }

        // Keep the waiting timers live. Only rebuild the text when a displayed second changes.
        int totalSeconds = 0;
        foreach (Order order in currentOrders)
            totalSeconds += order.SecondsWaiting;

        if (totalSeconds != lastTotalSeconds)
            RefreshOrdersText();
    }

    private void AddRandomOrder()
    {
        if (maxOrders > 0 && currentOrders.Count >= maxOrders)
        {
            ShowAnnouncement("Orders are piling up!");
            return;
        }

        string roll = RollNames[UnityEngine.Random.Range(0, RollNames.Length)];
        string customer = CustomerNames[UnityEngine.Random.Range(0, CustomerNames.Length)];
        Order order = new Order(roll, customer, Time.time);

        // Configure the customer before spawning them so their label and
        // patience settings are correct immediately.
        order.type = GetRandomCustomerType();
        // Give each customer type its own patience, rewards, and penalties.
        switch (order.type)
        {
            case CustomerType.Patient:
                // Patient customers wait the longest.
                order.patienceLimit = 60f;

                // Small penalty if they leave without being served.
                order.failurePenalty = 10;

                // Normal rewards for correct service.
                order.fastServeReward = fastServePoints;
                order.slowServeReward = slowServePoints;
                order.fastServeLimit = fastServeSeconds;

                // Patient customers stay after a wrong order,
                // but they lose some of their remaining patience.
                order.wrongOrderPenalty = 10;
                order.leavesAfterWrongOrder = false;
                order.patienceLossAfterWrongOrder = 10f;

                // Tells the customer which animation to play after receiving the wrong order.
                order.wrongOrderTrigger = "PatientWrongOrder";
                break;

            case CustomerType.Impatient:
                // Impatient customers leave quickly.
                order.patienceLimit = 20f;
                order.failurePenalty = 25;

                // They must be served quickly to earn the fast reward.
                order.fastServeReward = fastServePoints;
                order.slowServeReward = slowServePoints;
                order.fastServeLimit = 20f;

                // A wrong order makes them leave immediately.
                order.wrongOrderPenalty = 25;
                order.leavesAfterWrongOrder = true;

                // Tells the customer which animation to play after receiving the wrong order.
                order.wrongOrderTrigger = "ImpatientWrongOrder";
                break;

            case CustomerType.FoodCritic:
                // Food Critics are worth more points.
                order.patienceLimit = 40f;
                order.failurePenalty = 50;

                // Food Critics give double the normal rewards.
                order.fastServeReward = fastServePoints * 2;
                order.slowServeReward = slowServePoints * 2;
                order.fastServeLimit = fastServeSeconds;

                // They leave after receiving the wrong order.
                order.wrongOrderPenalty = 50;
                order.leavesAfterWrongOrder = true;

                // Tells the customer which animation to play after receiving the wrong order.
                order.wrongOrderTrigger = "FoodCriticWrongOrder";
                break;
        }

        currentOrders.Add(order);
        SpawnCustomer(order);
        ShowAnnouncement($"New Order: {order}");
        RefreshOrdersText();

        Debug.Log($"Spawned customer type: {order.type}");
    }

    // Selects a customer type based on the spawn chances.
    private CustomerType GetRandomCustomerType()
    {
        // Add all customer chances together.
        int totalChance =
            patientSpawnChance +
            impatientSpawnChance +
            foodCriticSpawnChance;

        // Choose a random number within the total chance range.
        int roll = UnityEngine.Random.Range(0, totalChance);

        // Check each customer type in order.
        if (roll < patientSpawnChance)
            return CustomerType.Patient;

        roll -= patientSpawnChance;

        if (roll < impatientSpawnChance)
            return CustomerType.Impatient;

        return CustomerType.FoodCritic;
    }

    // Removes the oldest order for this roll. Roll names are matched ignoring case, so "salmon roll" from PlayerInventory matches "Salmon Roll".
    public bool TryCompleteOrder(string rollName)
    {
        return TryCompleteOrder(rollName, out _);
    }

    // Same as above, but also tells you whose order it was.
    public bool TryCompleteOrder(string rollName, out string customer)
    {
        int index = currentOrders.FindIndex(o => string.Equals(o.roll, rollName, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            customer = string.Empty;
            return false;
        }

        Order order = currentOrders[index];
        customer = order.customer;
        AudioManager.Instance?.PlayCashier();
        AudioManager.Instance?.PlayHappyCustomer();
        RemoveOrder(order);
        return true;
    }

    private float CurrentOrderInterval()
    {
        float interval = orderInterval;
        if (score > fastestOrdersScore)
            interval = fastestOrderInterval;
        else if (score > fasterOrdersScore)
            interval = fasterOrderInterval;

        return Mathf.Max(0.1f, interval);
    }

    private void AddScore(int change)
    {
        if (change == 0)
            return;

        score += change;
        lastScoreChange = change;
        scoreChangeTimer = scoreChangeDisplaySeconds;
        RefreshOrdersText();
    }

    // Called by AssemblyStation when a roll is made. Accepts "salmon roll" or "Salmon Roll".
    public void AddPreparedRoll(string rollName)
    {
        preparedRolls.Add(NormalizeRollName(rollName));
        RefreshOrdersText();
    }

    public bool HasPreparedRoll(string rollName)
    {
        return FindPreparedRoll(rollName) >= 0;
    }

    public bool HasPreparedRolls()
    {
        return preparedRolls.Count > 0;
    }

    // Hands a prepared roll to this order's customer. Returns false if that roll hasn't been made yet.
    public bool TryServe(Order order)
    {
        if (order == null || !currentOrders.Contains(order))
            return false;

        if (preparedRolls.Count == 0)
            return false;

        string servedRoll = preparedRolls[0];

        bool correctOrder = string.Equals(
            servedRoll,
            order.roll,
            StringComparison.OrdinalIgnoreCase
        );

        // Remove the roll whether it is correct or incorrect.
        preparedRolls.RemoveAt(0);

        if (!correctOrder)
        {
            // Shake the camera more strongly for a wrong order.
            ShakeCamera(0.25f, 0.12f);

            // Use the penalty assigned to this specific customer type.
            AddScore(-order.wrongOrderPenalty);

            // Find the customer who received the wrong order.
            Customer customer = order.customerObject != null
                ? order.customerObject.GetComponent<Customer>()
                : null;

            // Play the Food Critic stomp animation.
            // Only try to play an animation if this customer type has one.
            if (customer != null &&
                !string.IsNullOrEmpty(order.wrongOrderTrigger))
            {
                customer.PlayWrongOrderAnimation(
                    order.wrongOrderTrigger
                );
            }
            
            if (order.leavesAfterWrongOrder)
            {
                // Impatient, Food Critic, VIP, Picky, and Allergic
                // customers leave immediately after a wrong order.
                RemoveOrder(order);
            }
            else
            {
                // Patient customers stay, but become less patient.
                order.patienceLimit = Mathf.Max(
                    1f,
                    order.patienceLimit - order.patienceLossAfterWrongOrder
                );
            }

            // Tell the player what happened and show the penalty.
            ShowAnnouncement(
                $"Wrong order! -{order.wrongOrderPenalty}"
            );

            // Play the angry customer sound.
            AudioManager.Instance?.PlayAngryCustomer();

            // The incorrect sushi was consumed,
            // so the player must make another one.
            return true;
        }

        float elapsed = order.Elapsed;

        if (elapsed <= order.fastServeLimit)
            AddScore(order.fastServeReward);
        else if (elapsed <= order.patienceLimit)
            AddScore(order.slowServeReward);

        AudioManager.Instance?.PlayCashier();
        AudioManager.Instance?.PlayHappyCustomer();

        RemoveOrder(order);
        return true;
    }

    private void RemoveOrder(Order order)
    {
        currentOrders.Remove(order);

        // Send the finished or expired customer away.
        if (order.customerObject != null)
        {
            StartCoroutine(ExitCustomer(order.customerObject));
            order.customerObject = null;
        }

        MoveCustomersForward();

        RefreshOrdersText();
    }

    private void MoveCustomersForward()
    {
        slotTaken.Clear();

        for (int i = 0; i < currentOrders.Count; i++)
        {
            currentOrders[i].slot = i;
            slotTaken.Add(true);
        }
    }

    private int FindPreparedRoll(string rollName)
    {
        return preparedRolls.FindIndex(r => string.Equals(r, rollName, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeRollName(string rollName)
    {
        foreach (string name in RollNames)
        {
            if (string.Equals(name, rollName, StringComparison.OrdinalIgnoreCase))
                return name;
        }
        return rollName;
    }

    private void SpawnCustomer(Order order)
    {
        order.slot = TakeFreeSlot();

        // Calculate where the customer will wait in line.
        Vector3 destination = customerAreaStart + customerSpacing * order.slot;

        // Start the customer at the entrance.
        Vector3 position = customerSpawnPoint;

        position.y = -0.7f;
        destination.y = -0.7f;

        GameObject root = new GameObject($"Customer - {order.customer}");
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, customerFacingYaw, 0f);

        GameObject model = CreateCustomerModel(root.transform);
        model.transform.localScale *= customerScale;

        // Size the collider and name label to whatever the model's real height turns out to be.
        Bounds bounds = GetRendererBounds(root, position);
        float height = Mathf.Max(0.5f, bounds.max.y - position.y);

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.height = height;
        collider.radius = Mathf.Clamp(height * 0.25f, 0.25f, 0.6f);
        collider.center = new Vector3(0f, height * 0.5f, 0f);

        CreateLabel(root.transform, $"{order.customer}\n{order.type}\n{order.roll}", height + 0.35f);

        Customer customer = root.AddComponent<Customer>();
        customer.Init(this, order);

        order.customerObject = root;
        StartCoroutine(PopIn(root.transform));
        Animator animator = model.GetComponentInChildren<Animator>();
        StartCoroutine(WalkToRegister(root.transform, order, animator));
    }

    private IEnumerator WalkToRegister(Transform customer, Order order, Animator animator)
    {
        while (customer != null && currentOrders.Contains(order))
        {
            Vector3 destination =
                customerAreaStart + customerSpacing * order.slot;

            destination.y = 0f;

            Vector3 direction = destination - customer.position;
            direction.y = 0f;

            if (direction.magnitude > 0.05f)
            {
                if (animator != null)
                    animator.SetBool("IsWalking", true);

                customer.position = Vector3.MoveTowards(
                    customer.position,
                    destination,
                    customerWalkSpeed * Time.deltaTime
                );

                if (direction.sqrMagnitude > 0.001f)
                {
                    customer.rotation = Quaternion.Slerp(
                        customer.rotation,
                        Quaternion.LookRotation(direction),
                        Time.deltaTime * 8f
                    );
                }
            }
            else
            {
                // Stay idle while waiting for the line to move.
                if (animator != null)
                    animator.SetBool("IsWalking", false);
            }

            // Keep checking in case the customer ahead leaves.
            yield return null;
        }

        if (animator != null)
            animator.SetBool("IsWalking", false);
    }

    private int TakeFreeSlot()
    {
        for (int i = 0; i < slotTaken.Count; i++)
        {
            if (!slotTaken[i])
            {
                slotTaken[i] = true;
                return i;
            }
        }

        slotTaken.Add(true);
        return slotTaken.Count - 1;
    }

    private float FindFloorHeight(Vector3 position)
    {
        if (Physics.Raycast(position + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        return customerAreaStart.y;
    }

    private GameObject CreateCustomerModel(Transform parent)
    {
        string modelName = CustomerModels[UnityEngine.Random.Range(0, CustomerModels.Length)];
        GameObject prefab = LoadModel(modelName);

        if (prefab != null)
        {
            GameObject model = Instantiate(prefab, parent, false);
            model.name = modelName;

            // Find the Animator already included with the character model.
            Animator animator = model.GetComponentInChildren<Animator>();

            // Add one if the imported model does not have one.
            if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            // Load the controller from Assets/Resources.
            RuntimeAnimatorController controller =
                Resources.Load<RuntimeAnimatorController>("CustomerAnimator");

            if (controller == null)
            {
                Debug.LogError(
                    "CustomerAnimator.controller was not found in Assets/Resources."
                );
            }
            else
            {
                animator.runtimeAnimatorController = controller;
            }

            // The script moves the customer, not the animation.
            animator.applyRootMotion = false;

            return model;
        }

        // Model not found: use a capsule so the game still works, and say why.
        Debug.LogWarning($"customer model '{modelName}' not found. Put the .fbx files in Assets/Resources/{ResourcesFolder}/ (needed for builds). Using a placeholder capsule.");
        GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        placeholder.name = "Placeholder Customer";
        placeholder.transform.SetParent(parent, false);
        placeholder.transform.localPosition = new Vector3(0f, 1f, 0f);
        Destroy(placeholder.GetComponent<Collider>());
        return placeholder;
    }

    private static GameObject LoadModel(string modelName)
    {
        GameObject prefab = Resources.Load<GameObject>($"{ResourcesFolder}/{modelName}");

#if UNITY_EDITOR
        if (prefab == null)
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EditorModelsFolder}/{modelName}.fbx");
#endif

        return prefab;
    }

    private static Bounds GetRendererBounds(GameObject root, Vector3 fallbackCenter)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(fallbackCenter + Vector3.up, new Vector3(0.6f, 2f, 0.6f));

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void CreateLabel(Transform parent, string label, float height)
    {
        GameObject textObject = new GameObject("Label");
        textObject.transform.SetParent(parent, false);
        textObject.transform.localPosition = new Vector3(0f, height, 0f);
        textObject.transform.rotation = Quaternion.Euler(20f, -90f, 0f); // same tilt as the station labels

        TextMesh text = textObject.AddComponent<TextMesh>();
        text.text = label;
        text.anchor = TextAnchor.LowerCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 40;
        text.characterSize = 0.04f;
        text.color = Color.white;
    }

    private static IEnumerator PopIn(Transform target)
    {
        const float duration = 0.25f;
        float t = 0f;

        while (t < duration)
        {
            if (target == null)
                yield break;

            t += Time.deltaTime;
            float s = Mathf.SmoothStep(0f, 1f, t / duration);
            target.localScale = Vector3.one * s;
            yield return null;
        }

        if (target != null)
            target.localScale = Vector3.one;
    }

    private void ShowAnnouncement(string message)
    {
        announcementText.text = message;
        announcementPanel.SetActive(true);
        announcementTimer = announcementDuration;
    }

    private void RefreshOrdersText()
    {
        StringBuilder builder = new StringBuilder($"<size=32><color=#FFFFFF><b>SCORE: {score}</b></color></size>");
        if (scoreChangeTimer > 0f)
        {
            string color = lastScoreChange > 0 ? ScoreUpColor : ScoreDownColor;
            string sign = lastScoreChange > 0 ? "+" : "";
            builder.Append($"  <color={color}>{sign}{lastScoreChange}</color>");
        }
        builder.Append("\n\nCurrent Orders:");
        int totalSeconds = 0;

        if (currentOrders.Count == 0)
        {
            builder.Append("\n- none yet");
        }
        else
        {
            for (int i = 0; i < currentOrders.Count; i++)
            {
                Order order = currentOrders[i];
                int seconds = order.SecondsRemaining;
                totalSeconds += seconds;
                builder.Append($"\n{i + 1}. {order} <color={TimerColor}>{seconds}s left</color>");
            }
        }

        builder.Append("\n\nReady to serve:");
        if (preparedRolls.Count == 0)
            builder.Append("\n- nothing yet");
        else
            builder.Append("\n- " + string.Join(", ", preparedRolls));

        ordersText.text = builder.ToString();
        lastTotalSeconds = totalSeconds;
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = LoadHudFont();

        // The inventory panel in KitchenHUD sits at the top-left (y -20 to -290), so these go below it.
        announcementPanel = CreatePanel("New Order Panel", transform, new Color(0.45f, 0.18f, 0.08f, 0.94f));
        SetRect(announcementPanel.GetComponent<RectTransform>(), new Vector2(20f, -310f), new Vector2(500f, 58f));
        announcementText = CreateText("New Order Text", announcementPanel.transform, font, 26, TextAnchor.MiddleLeft, Color.white);
        SetStretch(announcementText.rectTransform, 22f, 14f, 6f, 6f);

        int visibleLines = maxOrders > 0 ? maxOrders : 8;
        GameObject ordersPanel = CreatePanel("Current Orders Panel", transform, new Color(0.04f, 0.05f, 0.06f, 0.90f));
        SetRect(ordersPanel.GetComponent<RectTransform>(), new Vector2(20f, -385f), new Vector2(500f, 70f + 30f * visibleLines + 150f));
        ordersText = CreateText("Current Orders Text", ordersPanel.transform, font, 24, TextAnchor.UpperLeft, new Color(1f, 0.8f, 0.3f));
        ordersText.supportRichText = true; // needed for the red <color> timer text
        SetStretch(ordersText.rectTransform, 22f, 22f, 16f, 18f);
    }

    // HUD font: the AlteHaasGrotesk .ttf (UI Text can't use the TextMeshPro "SDF" asset).
    // For builds, put the .ttf in Assets/Resources/Fonts/. In the Editor it is also found anywhere in Assets.
    private const string HudFontName = "AlteHaasGrotesk";

    private static Font LoadHudFont()
    {
        Font font = null;
        foreach (Font candidate in Resources.LoadAll<Font>("Fonts"))
        {
            if (candidate.name.Contains(HudFontName) && !candidate.name.Contains("Bold"))
            {
                font = candidate;
                break;
            }
        }

#if UNITY_EDITOR
        if (font == null)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"{HudFontName} t:Font"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("Bold"))
                    continue;

                font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(path);
                if (font != null)
                    break;
            }
        }
#endif

        if (font == null)
        {
            Debug.LogWarning($"HUD font '{HudFontName}' (.ttf) not found. Put it in Assets/Resources/Fonts/. Using the default font.");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        return font;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static Text CreateText(string name, Transform parent, Font font, int size, TextAnchor anchor, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    // Anchored to the top-left corner of the screen.
    private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void SetStretch(RectTransform rect, float left, float right, float bottom, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private IEnumerator ExitCustomer(GameObject customerObject)
    {
        if (customerObject == null)
            yield break;

        Transform customer = customerObject.transform;
        Animator animator = customer.GetComponentInChildren<Animator>();

        if (animator != null)
            animator.SetBool("IsWalking", true);

        while (customer != null)
        {
            Vector3 direction =
                customerExitPoint - customer.position;

            direction.y = 0f;

            if (direction.magnitude <= 0.05f)
                break;

            customer.position = Vector3.MoveTowards(
                customer.position,
                customerExitPoint,
                customerWalkSpeed * Time.deltaTime
            );

            if (direction.sqrMagnitude > 0.001f)
            {
                customer.rotation = Quaternion.Slerp(
                    customer.rotation,
                    Quaternion.LookRotation(direction),
                    Time.deltaTime * 8f
                );
            }

            yield return null;
        }

        if (animator != null)
            animator.SetBool("IsWalking", false);

        if (customerObject != null)
            Destroy(customerObject);
    }

    // Finds the main camera and tells its follow script to shake.
    private void ShakeCamera(float duration, float magnitude)
    {
        Camera camera = Camera.main;

        // Stop if the scene does not have a main camera.
        if (camera == null)
            return;

        // Find the camera movement script.
        TopDownCameraFollow follow =
            camera.GetComponent<TopDownCameraFollow>();

        // Start the shake if the script exists.
        if (follow != null)
            follow.Shake(duration, magnitude);
    }

    // Waits for the stomp animation before making the customer leave.
    private IEnumerator RemoveOrderAfterWrongReaction(Order order)
    {
        yield return new WaitForSeconds(0.75f);

        if (currentOrders.Contains(order))
            RemoveOrder(order);
    }
}
