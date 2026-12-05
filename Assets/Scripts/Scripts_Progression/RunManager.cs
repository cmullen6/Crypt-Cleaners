using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    [Header("Scenes")]
    [Tooltip("Build index of the Hub scene. Entering this scene banks run resources.")]
    [SerializeField] private int hubSceneBuildIndex = 1;

    [Header("Health & Hub Upgrades")]
    [Tooltip("Upgrade ID in GameProgression that increases max health.")]
    [SerializeField] private string healthUpgradeID = "health_upgrade";

    [Tooltip("Extra max health granted per rank of the health upgrade.")]
    [SerializeField, Min(0)] private int healthPerRank = 1;

    [Tooltip("Fallback base max health if no PlayerHealth is found yet.")]
    [SerializeField, Min(1)] private int defaultBaseMaxHealth = 3;

    [Tooltip("How often (in seconds) RunManager checks PlayerHealth for damage or death changes.")]
    [SerializeField, Min(0.02f)] private float healthPollInterval = 0.05f;

    [Header("Run State & Death")]
    [SerializeField] private bool runActive;

    [Tooltip("If true, unbanked run resources are cleared when the player dies.")]
    [SerializeField] private bool loseResourcesOnDeath = false;

    [Header("Testing / Hub Reset Switch")]
    [Tooltip("When enabled, entering the Hub scene resets banked/progression values back to original defaults for testing.")]
    [SerializeField] private bool resetProgressionInHub = false;

    private int currentRunHealth;
    private int maxRunHealth;

    private PlayerHealth trackedPlayerHealth;
    private int lastObservedPlayerHealth = -1;
    private bool lastObservedPlayerDead = false;
    private float pollTimer;

    private readonly Dictionary<ResourceType, int> runResources =
        new Dictionary<ResourceType, int>();

    // Snapshot of resources earned up through completed rooms only.
    private readonly Dictionary<ResourceType, int> completedRoomResources =
        new Dictionary<ResourceType, int>();

    public bool RunActive => runActive;
    public int CurrentRunHealth => currentRunHealth;
    public int MaxRunHealth => maxRunHealth;

    public event Action OnRunResourcesChanged;
    public event Action<int, int> OnRunHealthChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ResetResourceDictionaries();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if (!runActive)
            return;

        pollTimer += Time.unscaledDeltaTime;
        if (pollTimer < healthPollInterval)
            return;

        pollTimer = 0f;
        ObservePlayerHealth();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Automatically bank run resources when returning to the Hub scene.
        if (scene.buildIndex == hubSceneBuildIndex)
        {
            if (runActive)
            {
                EndRun(bankCollectedResources: true);
            }
            else
            {
                ClearRunResources();
            }

            if (resetProgressionInHub)
            {
                ResetHubProgressionForTesting();
            }

            return;
        }

        if (!runActive)
            return;

        RefreshMaxHealthFromUpgrades(healToFull: false);
        BindAndSyncPlayerHealth(forceFullHealth: false);

        SyncAllWalletsInScene();
        OnRunResourcesChanged?.Invoke();
    }

    // Resets run and Hub progression back to starting values when the testing switch is active.
    public void ResetHubProgressionForTesting()
    {
        ResetResourceDictionaries();

        if (GameProgression.Instance != null)
        {
            GameProgression.Instance.ResetProgressForTesting();
        }

        SyncAllWalletsInScene();
        OnRunResourcesChanged?.Invoke();
        OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
    }

    public void StartNewRun(int baseMaxHealth = -1, bool healToFull = true)
    {
        int resolvedBaseMax = baseMaxHealth > 0 ? baseMaxHealth : defaultBaseMaxHealth;
        int upgradeRank = GetHealthUpgradeRank();
        int bonusHealth = Mathf.Max(0, upgradeRank) * Mathf.Max(0, healthPerRank);

        maxRunHealth = Mathf.Max(1, resolvedBaseMax + bonusHealth);
        currentRunHealth = healToFull
            ? maxRunHealth
            : Mathf.Clamp(currentRunHealth <= 0 ? maxRunHealth : currentRunHealth, 1, maxRunHealth);

        runActive = true;
        ResetResourceDictionaries();

        OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
        OnRunResourcesChanged?.Invoke();

        BindAndSyncPlayerHealth(forceFullHealth: healToFull);
    }

    public void RefreshMaxHealthFromUpgrades(bool healToFull = false)
    {
        int baseMax = trackedPlayerHealth != null
            ? Mathf.Max(defaultBaseMaxHealth, trackedPlayerHealth.MaxHealth)
            : defaultBaseMaxHealth;

        int bonusHealth = Mathf.Max(0, GetHealthUpgradeRank()) * Mathf.Max(0, healthPerRank);
        maxRunHealth = Mathf.Max(1, baseMax + bonusHealth);

        if (healToFull || currentRunHealth <= 0)
        {
            currentRunHealth = maxRunHealth;
        }
        else
        {
            currentRunHealth = Mathf.Clamp(currentRunHealth, 0, maxRunHealth);
        }

        OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
    }

    public int GetHealthUpgradeRank()
    {
        if (GameProgression.Instance == null || string.IsNullOrWhiteSpace(healthUpgradeID))
            return 0;

        return GameProgression.Instance.GetUpgradeRank(healthUpgradeID);
    }

    public void ResetHealthToFull()
    {
        RefreshMaxHealthFromUpgrades(healToFull: true);
        BindAndSyncPlayerHealth(forceFullHealth: true);
    }

    private void BindAndSyncPlayerHealth(bool forceFullHealth)
    {
        trackedPlayerHealth = FindFirstObjectByType<PlayerHealth>();
        if (trackedPlayerHealth == null)
            return;

        if (!runActive)
        {
            StartNewRun(trackedPlayerHealth.MaxHealth, healToFull: true);
            return;
        }

        if (forceFullHealth)
        {
            currentRunHealth = maxRunHealth;
        }

        trackedPlayerHealth.ApplyRunHealthState(maxRunHealth, currentRunHealth);
        lastObservedPlayerHealth = trackedPlayerHealth.CurrentHealth;
        lastObservedPlayerDead = trackedPlayerHealth.IsDead;
        OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
    }

    private void ObservePlayerHealth()
    {
        if (trackedPlayerHealth == null)
        {
            trackedPlayerHealth = FindFirstObjectByType<PlayerHealth>();
            if (trackedPlayerHealth == null)
                return;

            lastObservedPlayerHealth = trackedPlayerHealth.CurrentHealth;
            lastObservedPlayerDead = trackedPlayerHealth.IsDead;
        }

        bool isDeadNow = trackedPlayerHealth.IsDead;
        int hpNow = trackedPlayerHealth.CurrentHealth;

        // Player died -> reset run health back to full so they have full health after death/respawn.
        if (isDeadNow && !lastObservedPlayerDead)
        {
            lastObservedPlayerDead = true;
            lastObservedPlayerHealth = hpNow;

            if (loseResourcesOnDeath)
            {
                ClearRunResources();
            }
            else
            {
                // Discard pickups collected in the room the player died in; keep completed-room totals.
                RestoreCompletedRoomResources();
            }

            currentRunHealth = maxRunHealth;
            OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
            return;
        }

        // Player resurrected or respawned after death -> ensure full health is applied cleanly.
        if (!isDeadNow && lastObservedPlayerDead)
        {
            lastObservedPlayerDead = false;
            currentRunHealth = maxRunHealth;
            trackedPlayerHealth.ApplyRunHealthState(maxRunHealth, currentRunHealth);
            lastObservedPlayerHealth = trackedPlayerHealth.CurrentHealth;
            OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
            return;
        }

        // Normal damage/healing during an active run.
        if (hpNow != lastObservedPlayerHealth)
        {
            lastObservedPlayerHealth = hpNow;
            currentRunHealth = Mathf.Clamp(hpNow, 0, maxRunHealth);
            OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
        }
    }

    public int GetRunResource(ResourceType type)
    {
        return runResources.TryGetValue(type, out int amount) ? amount : 0;
    }

    public void AddRunResource(ResourceType type, int amount)
    {
        if (amount <= 0)
            return;

        if (!runActive)
        {
            StartNewRun();
        }

        runResources[type] = GetRunResource(type) + amount;
        OnRunResourcesChanged?.Invoke();
    }

    // Locks in all resources collected up to exiting a completed room.
    public void CommitCurrentRoomResources()
    {
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            completedRoomResources[type] = GetRunResource(type);
        }
    }

    // Rolls back current run resources to only what was committed from completed rooms.
    private void RestoreCompletedRoomResources()
    {
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            runResources[type] = completedRoomResources.TryGetValue(type, out int amount)
                ? Mathf.Max(0, amount)
                : 0;
        }

        SyncAllWalletsInScene();
        OnRunResourcesChanged?.Invoke();
    }

    public void BankRunResources()
    {
        if (GameProgression.Instance != null)
        {
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                int bankableAmount = completedRoomResources.TryGetValue(type, out int amount)
                    ? amount
                    : 0;

                if (bankableAmount > 0)
                {
                    GameProgression.Instance.AddResource(type, bankableAmount);
                }
            }
        }

        ClearRunResources();
    }

    public void ClearRunResources()
    {
        ResetResourceDictionaries();
        SyncAllWalletsInScene();
        OnRunResourcesChanged?.Invoke();
    }

    public void EndRun(bool bankCollectedResources)
    {
        if (bankCollectedResources)
        {
            BankRunResources();
        }
        else
        {
            ClearRunResources();
        }

        runActive = false;
        currentRunHealth = 0;
        maxRunHealth = 0;
        lastObservedPlayerHealth = -1;
        lastObservedPlayerDead = false;
        trackedPlayerHealth = null;
        OnRunHealthChanged?.Invoke(currentRunHealth, maxRunHealth);
    }

    private void SyncAllWalletsInScene()
    {
        RunResourceWallet wallet = FindFirstObjectByType<RunResourceWallet>();
        if (wallet != null)
        {
            SyncWalletFromRun(wallet);
        }
    }

    private void SyncWalletFromRun(RunResourceWallet wallet)
    {
        wallet.ClearRunResources();
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            int amount = GetRunResource(type);
            if (amount > 0)
            {
                wallet.AddResource(type, amount);
            }
        }
    }

    private void ResetResourceDictionaries()
    {
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            runResources[type] = 0;
            completedRoomResources[type] = 0;
        }
    }
}