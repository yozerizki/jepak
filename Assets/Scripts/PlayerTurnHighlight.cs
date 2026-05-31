using UnityEngine;

public class PlayerTurnHighlight : MonoBehaviour
{
    [Header("Pulse")]
    [SerializeField] private float pulseScale = 1.12f;
    [SerializeField] private float pulseSpeed = 5f;

    [Header("Color")]
    [SerializeField] private Color activeTint = new Color(1f, 0.96f, 0.65f, 1f);

    private PlayerMovement playerMovement;
    private GameTurnManager turnManager;
    private SpriteRenderer spriteRenderer;

    private Vector3 baseScale;
    private Color baseColor = Color.white;
    private bool hasBaseColor = false;
    private bool isActive = false;

    void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        baseScale = transform.localScale;

        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
            hasBaseColor = true;
        }
    }

    void OnEnable()
    {
        AttachToTurnManager();
    }

    void OnDisable()
    {
        if (turnManager != null)
        {
            turnManager.TurnChanged -= OnTurnChanged;
        }

        ApplyInactiveVisual();
    }

    void Update()
    {
        if (!isActive)
        {
            return;
        }

        float pulse = 1f + (Mathf.Sin(Time.time * pulseSpeed) * (pulseScale - 1f));
        transform.localScale = baseScale * pulse;
    }

    void AttachToTurnManager()
    {
        turnManager = FindObjectOfType<GameTurnManager>();
        if (turnManager == null)
        {
            ApplyInactiveVisual();
            return;
        }

        turnManager.TurnChanged -= OnTurnChanged;
        turnManager.TurnChanged += OnTurnChanged;
        OnTurnChanged(turnManager.GetCurrentPlayerMovement());
    }

    void OnTurnChanged(PlayerMovement currentPlayer)
    {
        if (currentPlayer != null && playerMovement != null && currentPlayer == playerMovement)
        {
            ApplyActiveVisual();
            return;
        }

        ApplyInactiveVisual();
    }

    void ApplyActiveVisual()
    {
        isActive = true;
        if (hasBaseColor && spriteRenderer != null)
        {
            spriteRenderer.color = activeTint;
        }
    }

    void ApplyInactiveVisual()
    {
        isActive = false;
        transform.localScale = baseScale;
        if (hasBaseColor && spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
    }
}