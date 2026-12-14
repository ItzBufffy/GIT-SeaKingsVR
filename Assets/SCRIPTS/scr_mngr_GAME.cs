using System;
using UnityEngine;
using UnityEngine.InputSystem;
using GorillaLocomotion;

// Состояния игры
public enum GameState
{
    Playing,      // обычная игра
    BeltInspect,  // осмотр пояса (взгляд вниз)
    Dialogue,     // разговор с NPC
    Menu,         // открыто меню
    Dead          // игрок мёртв, ждём респавн
}

// Режим оружия
public enum WeaponMode
{
    Fists,
    Sword,
    Bow
}

// Главный менеджер-судья.
// Хранит состояние игры и режим оружия, обрабатывает смерть и респавн.
// Ничего не рисует и не считает урон: только хранит состояние и рассылает события.
public class scr_mngr_GAME : MonoBehaviour
{
    // Единственная точка доступа (синглтон). Остальные менеджеры общаются с GAME через события.
    public static scr_mngr_GAME Instance { get; private set; }

    [Header("Ссылки")]
    [SerializeField] private scr_PLAYER player;

    [Header("Респавн")]
    [Tooltip("Точки спавна. При респавне выбирается случайная.")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Сколько престижа теряется при смерти")]
    [SerializeField] private int prestigePenalty = 10;

    [Header("Движение")]
    [Tooltip("Блокировать придание скорости от толчка рук вне состояния Playing/BeltInspect")]
    [SerializeField] private bool blockMovementOutsidePlay = true;

    [Header("Отладка (только для просмотра)")]
    [SerializeField] private GameState debugState;

    // Текущее состояние и режим оружия (только чтение снаружи)
    public GameState CurrentState { get; private set; } = GameState.Playing;
    public WeaponMode CurrentWeaponMode { get; private set; } = WeaponMode.Fists;

    // События
    public event Action<GameState, GameState> OnGameStateChanged; // (старое, новое)
    public event Action<WeaponMode> OnWeaponModeChanged;
    public event Action OnPlayerDied;
    public event Action OnPlayerRespawned;

    // Быстрые проверки для других менеджеров
    public bool CanFight => CurrentState == GameState.Playing;
    public bool CanUseInventory => CurrentState == GameState.Playing || CurrentState == GameState.BeltInspect;

    // Действие кнопки меню (L_Menu Button). Создаётся в коде, настраивать в инспекторе не нужно.
    private InputAction menuAction;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (player == null)
        {
            player = FindAnyObjectByType<scr_PLAYER>();
        }

        // Левая кнопка Menu на контроллере + клавиша M для тестов без очков
        menuAction = new InputAction("Menu", InputActionType.Button);
        menuAction.AddBinding("<XRController>{LeftHand}/menuButton");
        menuAction.AddBinding("<Keyboard>/m");
    }

    private void OnEnable()
    {
        menuAction.Enable();
        menuAction.performed += OnMenuPressed;

        if (player != null)
        {
            player.OnDied += HandlePlayerDied;
        }
    }

    private void OnDisable()
    {
        menuAction.performed -= OnMenuPressed;
        menuAction.Disable();

        if (player != null)
        {
            player.OnDied -= HandlePlayerDied;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Состояния ----------

    // Попытка сменить состояние. Возвращает true, если переход разрешён и выполнен.
    public bool TrySetState(GameState newState)
    {
        if (newState == CurrentState) return false;
        if (!IsTransitionAllowed(CurrentState, newState)) return false;

        SetState(newState);
        return true;
    }

    // Правила переходов
    private bool IsTransitionAllowed(GameState from, GameState to)
    {
        // Из смерти выходим только через RequestRespawn()
        if (from == GameState.Dead) return false;

        switch (to)
        {
            case GameState.Dead:
                return true;                                   // смерть перебивает всё
            case GameState.Menu:
                return true;                                   // меню перебивает всё, кроме смерти
            case GameState.Playing:
                return true;                                   // возврат в игру из любого состояния
            case GameState.BeltInspect:
                return from == GameState.Playing;              // пояс только из обычной игры
            case GameState.Dialogue:
                return from == GameState.Playing;              // диалог только из обычной игры
            default:
                return false;
        }
    }

    // Принудительная смена состояния (внутренний метод)
    private void SetState(GameState newState)
    {
        GameState oldState = CurrentState;
        CurrentState = newState;
        debugState = newState;
        Debug.Log($"scr_mngr_GAME: состояние {oldState} -> {newState}");

        ApplyMovementRules();
        OnGameStateChanged?.Invoke(oldState, newState);
    }

    // Блокировка толчков рук в GorillaLocomotion вне обычной игры
    private void ApplyMovementRules()
    {
        if (!blockMovementOutsidePlay) return;
        if (GORILLA_player.Instance == null) return;

        bool allowMovement = CurrentState == GameState.Playing || CurrentState == GameState.BeltInspect;
        GORILLA_player.Instance.disableMovement = !allowMovement;
    }

    // Кнопка меню: открыть / закрыть
    private void OnMenuPressed(InputAction.CallbackContext ctx)
    {
        if (CurrentState == GameState.Menu)
        {
            TrySetState(GameState.Playing);
        }
        else
        {
            TrySetState(GameState.Menu);
        }
    }

    // ---------- Режим оружия ----------

    // Смена режима разрешена в обычной игре и при осмотре пояса
    // (быстрая экипировка из ячейки происходит именно в состоянии BeltInspect).
    public bool SetWeaponMode(WeaponMode mode)
    {
        if (!CanUseInventory) return false;
        if (mode == CurrentWeaponMode) return false;

        CurrentWeaponMode = mode;
        OnWeaponModeChanged?.Invoke(mode);
        return true;
    }

    // ---------- Смерть и респавн ----------

    // Кнопка «умереть» в меню вызывает этот метод
    public void KillPlayer()
    {
        if (player != null)
        {
            player.Die(); // дальше сработает событие OnDied -> HandlePlayerDied
        }
    }

    // Реакция на смерть игрока (от нуля здоровья или из меню)
    private void HandlePlayerDied()
    {
        if (CurrentState == GameState.Dead) return;

        SetState(GameState.Dead);
        OnPlayerDied?.Invoke();
    }

    // Кнопка «переродиться» в меню вызывает этот метод
    public void RequestRespawn()
    {
        if (CurrentState != GameState.Dead) return;

        Transform point = GetRandomSpawnPoint();
        TeleportPlayer(point);

        if (player != null)
        {
            player.Respawn(prestigePenalty);
        }

        // После респавна возвращаемся к кулакам
        CurrentWeaponMode = WeaponMode.Fists;
        OnWeaponModeChanged?.Invoke(CurrentWeaponMode);

        SetState(GameState.Playing);
        OnPlayerRespawned?.Invoke();
    }

    private Transform GetRandomSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("scr_mngr_GAME: не заданы точки спавна, игрок остаётся на месте.");
            return null;
        }
        return spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
    }

    // Телепорт с учётом особенностей GorillaLocomotion
    private void TeleportPlayer(Transform point)
    {
        GORILLA_player loco = GORILLA_player.Instance;
        if (loco == null || point == null) return;

        Rigidbody rb = loco.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Обнуляем скорость, иначе игрока «унесёт» после телепорта
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        loco.transform.position = point.position;
        loco.transform.rotation = Quaternion.Euler(0f, point.eulerAngles.y, 0f);
        Physics.SyncTransforms();

        // Сферы-«следопыты» рук лежат в PLAYER_VR, а не внутри PLAYER_body, поэтому
        // после телепорта они остаются на старом месте. Переносим их к контроллерам
        // (с учётом смещения руки), иначе GORILLA_player «притянет» игрока к старым позициям рук.
        if (loco.leftHandFollower != null && loco.leftHandTransform != null)
        {
            loco.leftHandFollower.position = loco.leftHandTransform.position
                + loco.leftHandTransform.rotation * loco.leftHandOffset;
        }
        if (loco.rightHandFollower != null && loco.rightHandTransform != null)
        {
            loco.rightHandFollower.position = loco.rightHandTransform.position
                + loco.rightHandTransform.rotation * loco.rightHandOffset;
        }
        loco.InitializeValues();
    }

    // ---------- Тестирование в редакторе без очков ----------

    [ContextMenu("Тест: убить игрока")]
    private void TestKill() => KillPlayer();

    [ContextMenu("Тест: респавн")]
    private void TestRespawn() => RequestRespawn();
}
