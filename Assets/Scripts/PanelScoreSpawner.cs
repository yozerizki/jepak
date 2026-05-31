using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PanelScoreSpawner : MonoBehaviour
{
    [SerializeField] private GameObject panelScorePrefab;
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private bool useRelativeSpacing = true;
    [SerializeField] private float spacingScreenRatio = 0.02f;
    [SerializeField] private float verticalSpacing = 12f;
    [SerializeField] private float waitForPlayersSeconds = 2f;

    private readonly List<ScoreEntryBinding> entries = new List<ScoreEntryBinding>();
    private GameTurnManager turnManager;

    void Start()
    {
        StartCoroutine(Setup());
    }

    void OnDestroy()
    {
        if (turnManager != null)
        {
            turnManager.TurnChanged -= OnTurnChanged;
        }
    }

    IEnumerator Setup()
    {
        if (panelScorePrefab == null)
        {
            Debug.LogWarning("PanelScoreSpawner: panelScorePrefab is not assigned.");
            yield break;
        }

        if (FindObjectOfType<PanelScoreEntry>() != null)
        {
            yield break;
        }

        if (targetCanvas == null)
        {
            targetCanvas = FindObjectOfType<Canvas>();
        }

        if (targetCanvas == null)
        {
            Debug.LogWarning("PanelScoreSpawner: No Canvas found in scene.");
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < waitForPlayersSeconds && FindObjectsOfType<PlayerScore>().Length == 0)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        PlayerScore[] players = FindObjectsOfType<PlayerScore>();
        if (players.Length == 0)
        {
            Debug.LogWarning("PanelScoreSpawner: No PlayerScore found in scene.");
            yield break;
        }

        System.Array.Sort(players, (a, b) => GetPlayerNumber(a).CompareTo(GetPlayerNumber(b)));

        RectTransform templateRect = panelScorePrefab.GetComponent<RectTransform>();
        if (templateRect == null)
        {
            Debug.LogWarning("PanelScoreSpawner: PanelScore prefab is missing a RectTransform.");
            yield break;
        }

        RectValues baseRectValues = new RectValues(templateRect);
        float panelHeight = Mathf.Abs(templateRect.rect.height);
        float additionalSpacing = GetAdditionalSpacing();
        float rowSpacing = panelHeight + additionalSpacing;

        for (int i = 0; i < players.Length; i++)
        {
            GameObject instance = Instantiate(panelScorePrefab, targetCanvas.transform);
            instance.name = panelScorePrefab.name + " " + (i + 1);
            instance.transform.SetSiblingIndex(0);

            RectTransform rectTransform = instance.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                RectValues instanceValues = baseRectValues;
                Vector2 anchoredPosition = instanceValues.AnchoredPosition;
                anchoredPosition.y -= i * rowSpacing;
                instanceValues.AnchoredPosition = anchoredPosition;

                instanceValues.ApplyTo(rectTransform);
                rectTransform.localScale = Vector3.one;
            }

            PanelScoreEntry entry = instance.GetComponent<PanelScoreEntry>();
            if (entry == null)
            {
                entry = instance.AddComponent<PanelScoreEntry>();
            }

            int playerNumber = GetPlayerNumber(players[i]);
            entries.Add(new ScoreEntryBinding
            {
                Score = players[i],
                Entry = entry,
                PlayerNumber = playerNumber
            });
        }

        UpdateAllScores();

        turnManager = FindObjectOfType<GameTurnManager>();
        if (turnManager != null)
        {
            turnManager.TurnChanged += OnTurnChanged;
        }
    }

    void OnTurnChanged(PlayerMovement player)
    {
        UpdateAllScores();
    }

    void UpdateAllScores()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            ScoreEntryBinding binding = entries[i];
            if (binding.Score == null || binding.Entry == null)
            {
                continue;
            }

            binding.Entry.SetScore(binding.PlayerNumber, binding.Score.Score);
        }
    }

    int GetPlayerNumber(PlayerScore score)
    {
        if (score == null)
        {
            return 1;
        }

        string name = score.gameObject.name;
        if (!string.IsNullOrEmpty(name))
        {
            string[] parts = name.Split(' ');
            if (parts.Length > 1 && int.TryParse(parts[parts.Length - 1], out int number))
            {
                return number;
            }
        }

        return 1;
    }

    float GetAdditionalSpacing()
    {
        if (!useRelativeSpacing)
        {
            return Mathf.Max(0f, verticalSpacing);
        }

        RectTransform canvasRect = targetCanvas != null ? targetCanvas.GetComponent<RectTransform>() : null;
        float canvasHeight = canvasRect != null && canvasRect.rect.height > 0f
            ? canvasRect.rect.height
            : Screen.height;

        float ratio = Mathf.Max(0f, spacingScreenRatio);
        return canvasHeight * ratio;
    }

    struct ScoreEntryBinding
    {
        public PlayerScore Score;
        public PanelScoreEntry Entry;
        public int PlayerNumber;
    }

    struct RectValues
    {
        public Vector2 AnchorMin;
        public Vector2 AnchorMax;
        public Vector2 Pivot;
        public Vector2 OffsetMin;
        public Vector2 OffsetMax;
        public Vector2 AnchoredPosition;
        public Vector2 SizeDelta;

        public RectValues(RectTransform rectTransform)
        {
            AnchorMin = rectTransform.anchorMin;
            AnchorMax = rectTransform.anchorMax;
            Pivot = rectTransform.pivot;
            OffsetMin = rectTransform.offsetMin;
            OffsetMax = rectTransform.offsetMax;
            AnchoredPosition = rectTransform.anchoredPosition;
            SizeDelta = rectTransform.sizeDelta;
        }

        public void ApplyTo(RectTransform rectTransform)
        {
            rectTransform.anchorMin = AnchorMin;
            rectTransform.anchorMax = AnchorMax;
            rectTransform.pivot = Pivot;
            rectTransform.offsetMin = OffsetMin;
            rectTransform.offsetMax = OffsetMax;
            rectTransform.anchoredPosition = AnchoredPosition;
            rectTransform.sizeDelta = SizeDelta;
        }
    }
}
