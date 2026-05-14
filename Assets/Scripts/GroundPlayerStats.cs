using UnityEngine;

/// <summary>
/// Stats system for ground-based player on planet surface.
/// Handles health, damage, items, and roguelike progression.
/// </summary>
public class GroundPlayerStats : MonoBehaviour
{
    [Header("Player Progression")]
    public int maxLevel = 30;
    public int level = 1;
    public int experience = 0;
    /// <summary>XP needed for the next level. Starts at 80, multiplied by 1.55 each level (RoR2 curve).</summary>
    public int expToNextLevel = 80;

    [Header("Currency")]
    public int money = 0;

    [Header("Item Inventory")]
    /// <summary>All items collected from chests this run, in order of acquisition.</summary>
    public System.Collections.Generic.List<ItemData> collectedItems = new System.Collections.Generic.List<ItemData>();

    [Header("Item Bonuses")]
    /// <summary>Additive range multiplier bonus from chest items. 0 = no bonus; 0.5 = +50% range.</summary>
    public float rangeMultiplierBonus = 0f;
    /// <summary>HP restored per second from Repair Nanites items. 0 = no regen.</summary>
    public float healPerSecond = 0f;
    /// <summary>Cumulative chance (0–1) that the next chest is free. Each Lucky Token adds 0.20.</summary>
    public float nextChestFreeChance = 0f;

    [Header("Core Stats")]
    // bonusPerLevel mirrors RoR2 percentage gains: +30% base HP, +20% base damage per level.
    public PlayerStat maxHealth   = new PlayerStat("Health",       100f, 30f);
    public PlayerStat moveSpeed   = new PlayerStat("Speed",          5f,  0.5f);
    public PlayerStat damage      = new PlayerStat("Damage",        10f,  2f);
    public PlayerStat attackSpeed = new PlayerStat("Attack Speed",   1f,  0.1f);

    [Header("Health")]
    public float currentHealth;

    [Header("Invulnerability")]
    public float invulnerabilityDuration = 0.1f;
    private float invulnEndTime;

    [Header("Run Statistics")]
    [Tooltip("Total XP received this run (before level deductions).")]
    public int   totalXPGained    = 0;
    [Tooltip("Total money picked up this run.")]
    public int   totalMoneyGained = 0;
    [Tooltip("Total money spent at chests this run.")]
    public int   totalMoneySpent  = 0;
    [Tooltip("Total damage received from enemies this run.")]
    public int   totalDamageTaken = 0;
    [Tooltip("Number of times health dropped below 25%% max this run.")]
    public int   nearDeathCount   = 0;
    private bool _wasNearDeath    = false;

    public bool IsInvulnerable => Time.time < invulnEndTime;
    public bool IsAlive => currentHealth > 0;

    /// <summary>Fired once when the player's health reaches zero.</summary>
    public static event System.Action OnPlayerDeath;

    /// <summary>
    /// Fired each time the player gains a level. Passes the new level number.
    /// Subscribe here to show a level-up choice UI (weapons / upgrades).
    /// </summary>
    public static event System.Action<int> OnLevelUp;

    void Update()
    {
        if (healPerSecond > 0f && IsAlive && currentHealth < maxHealth.currentValue)
            Heal(healPerSecond * Time.deltaTime);
    }

    void Awake()
    {
        currentHealth = maxHealth.currentValue;

        // Check if returning from space hub with saved stats
        if (SceneTransitionManager.Instance != null && 
            SceneTransitionManager.Instance.HasSavedPlayerData())
        {
            LoadSavedStats();
        }
    }

    public void TakeDamage(float dmg)
    {
        if (IsInvulnerable || !IsAlive) return;

        currentHealth -= dmg;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth.currentValue);
        totalDamageTaken += Mathf.RoundToInt(dmg);

        invulnEndTime = Time.time + invulnerabilityDuration;

        // Spawn damage popup if system exists
        DamagePopup.Create(transform.position + Vector3.up * 2f, Mathf.RoundToInt(dmg));
        SoundManager.Play(SoundEvent.PlayerHit);

        UpdateHeartbeat();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth.currentValue);
        UpdateHeartbeat();
    }

    public void GainExperience(int exp)
    {
        if (level >= maxLevel) return;

        totalXPGained += exp;
        experience    += exp;

        while (experience >= expToNextLevel && level < maxLevel)
        {
            LevelUp();
        }

        // At max level, clamp XP so it doesn't overflow.
        if (level >= maxLevel)
            experience = 0;
    }

    private void LevelUp()
    {
        level++;
        experience -= expToNextLevel;

        // RoR2-style exponential curve: each level costs 1.55× the previous.
        expToNextLevel = Mathf.RoundToInt(expToNextLevel * 1.55f);

        // RoR2-style stat gains: +30% base HP, +20% base damage per level.
        maxHealth.ApplyBonus(maxHealth.bonusPerLevel);
        damage.ApplyBonus(damage.bonusPerLevel);
        attackSpeed.ApplyBonus(attackSpeed.bonusPerLevel);
        currentHealth = maxHealth.currentValue;   // heal to new max on level-up

        if (level >= maxLevel)
            Debug.Log($"[LevelUp] Max level reached! ({maxLevel})");
        else
            Debug.Log($"[LevelUp] Level {level} | next level at {expToNextLevel} XP");

        // Notify listeners (level-up choice UI subscribes here).
        OnLevelUp?.Invoke(level);
        SoundManager.Play(SoundEvent.LevelUp);
    }

    private void Die()
    {
        Debug.Log("Player Died!");
        GameTimer.Instance?.StopTimer();
        SoundManager.StopHeartbeat();
        SoundManager.Play(SoundEvent.PlayerDeath);

        // Guarantee the game over HUD exists even if it wasn't placed in the scene.
        if (FindObjectOfType<GroundGameOverHUD>() == null)
            new GameObject("GroundGameOverHUD").AddComponent<GroundGameOverHUD>();

        OnPlayerDeath?.Invoke();
    }

    /// <summary>
    /// Add currency to the player's wallet.
    /// </summary>
    public void GainMoney(int amount)
    {
        int gained = Mathf.Max(0, amount);
        money             += gained;
        totalMoneyGained  += gained;
        Debug.Log($"[Money] +{amount} | Total: {money}");
    }

    /// <summary>
    /// Attempt to spend currency. Returns true and deducts the amount if affordable,
    /// returns false without touching the balance if not.
    /// </summary>
    public bool SpendMoney(int amount)
    {
        if (amount > money) return false;
        money            -= amount;
        totalMoneySpent  += amount;
        Debug.Log($"[Money] -{amount} | Total: {money}");
        return true;
    }

    private void LoadSavedStats()
    {
        PlayerStatsData data = SceneTransitionManager.Instance.GetSavedPlayerData();

        if (data != null)
        {
            level = data.level;
            experience = data.experience;
            currentHealth = data.currentHealth;
            maxHealth.currentValue = data.maxHealthValue;
            money = data.money;

            Debug.Log($"Loaded stats: Level {level}, HP {currentHealth}/{maxHealth.currentValue}, Money {money}");
        }
    }

    /// <summary>
    /// Adds an item to the inventory and applies its stat bonus.
    /// Call this instead of ApplyItemBonus when granting items from chests.
    /// </summary>
    public void AddItem(ItemData item)
    {
        collectedItems.Add(item);
        ApplyItemBonus(item.statName, item.bonus);
    }

    /// <summary>
    /// Starts or stops the heartbeat loop based on current health.
    /// Threshold: below 25% max HP → heartbeat on; above → off.
    /// </summary>
    private void UpdateHeartbeat()
    {
        bool isNearDeath = currentHealth <= maxHealth.currentValue * 0.25f;

        if (isNearDeath && !_wasNearDeath)
        {
            nearDeathCount++;
            SoundManager.StartHeartbeat();
        }
        else if (!isNearDeath)
        {
            SoundManager.StopHeartbeat();
        }

        _wasNearDeath = isNearDeath;
    }

    /// <summary>
    /// Apply item effects to stats (for roguelike items/powerups)
    /// </summary>
    public void ApplyItemBonus(string statName, float bonus)
    {
        switch (statName.ToLower())
        {
            case "health":
                maxHealth.ApplyBonus(bonus);
                currentHealth = Mathf.Min(currentHealth + bonus, maxHealth.currentValue);
                break;
            case "speed":
                moveSpeed.ApplyBonus(bonus);
                break;
            case "damage":
                damage.ApplyBonus(bonus);
                break;
            case "attackspeed":
                attackSpeed.ApplyBonus(bonus);
                break;
            case "range":
                rangeMultiplierBonus += bonus;
                break;
            case "regen":
                healPerSecond += bonus;
                break;
            case "nextfree":
                nextChestFreeChance += bonus;
                break;
        }
    }
}
