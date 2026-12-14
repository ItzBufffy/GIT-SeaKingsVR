using System;
using UnityEngine;

// Здоровье и характеристики игрока.
// Вешается на объект PLAYER_body (где уже есть Rigidbody и GorillaLocomotion.GORILLA_player).
// Скрипт ничего не знает о других менеджерах: он только хранит данные и сообщает о них событиями.
public class scr_PLAYER : MonoBehaviour
{
    [Header("Здоровье")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Престиж (декоративная величина)")]
    [SerializeField] private int startPrestige = 0;

    [Header("Отладка (только для просмотра, не редактировать)")]
    [SerializeField] private float debugHealth;
    [SerializeField] private int debugPrestige;
    [SerializeField] private bool debugIsDead;

    // Текущие значения
    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public int Prestige { get; private set; }
    public bool IsDead { get; private set; }

    // События (на них подписываются менеджеры и интерфейс)
    public event Action<float, float> OnHealthChanged; // (текущее, максимальное)
    public event Action<int> OnPrestigeChanged;        // (новое значение престижа)
    public event Action OnDied;
    public event Action OnRespawned;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        Prestige = startPrestige;
        RefreshDebug();
        Debug.Log($"scr_PLAYER: старт, здоровье={CurrentHealth}, престиж={Prestige}");
    }

    // Получение урона. Вызывается мобами, оружием, другими игроками (позже через сеть).
    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        RefreshDebug();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    // Лечение
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        RefreshDebug();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    // Смерть. Вызывается при нуле здоровья или из меню (опция «умереть»).
    public void Die()
    {
        if (IsDead) return;

        IsDead = true;
        CurrentHealth = 0f;
        RefreshDebug();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDied?.Invoke();
        Debug.Log($"scr_PLAYER: смерть, здоровье={CurrentHealth}");
    }

    // Возрождение. Инвентарь и навыки не трогаем, теряется только престиж.
    public void Respawn(int prestigePenalty)
    {
        IsDead = false;
        CurrentHealth = maxHealth;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        Prestige = Mathf.Max(0, Prestige - Mathf.Max(0, prestigePenalty));
        RefreshDebug();
        OnPrestigeChanged?.Invoke(Prestige);

        OnRespawned?.Invoke();
        Debug.Log($"scr_PLAYER: респавн, здоровье={CurrentHealth}, престиж={Prestige}");
    }

    // Копирует текущие значения в видимые в инспекторе поля (только для отладки)
    private void RefreshDebug()
    {
        debugHealth = CurrentHealth;
        debugPrestige = Prestige;
        debugIsDead = IsDead;
    }
}
