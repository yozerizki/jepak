using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class HeroSelectionManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panelChooseHero;
    [SerializeField] private Button hero1Button;
    [SerializeField] private Button hero2Button;
    [SerializeField] private Button hero3Button;
    [SerializeField] private Button hero4Button;
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text pilihHeroText;
    [SerializeField] private TMP_Text hero1OwnerText;
    [SerializeField] private TMP_Text hero2OwnerText;
    [SerializeField] private TMP_Text hero3OwnerText;
    [SerializeField] private TMP_Text hero4OwnerText;

    [Header("Hero Sprites")]
    [SerializeField] private Sprite hero1Sprite;
    [SerializeField] private Sprite hero2Sprite;
    [SerializeField] private Sprite hero3Sprite;
    [SerializeField] private Sprite hero4Sprite;

    [Header("Selection Highlight")]
    [SerializeField] private float selectedDarkenFactor = 0.7f;
    [SerializeField] private float takenDarkenFactor = 0.4f;

    [Header("Owner Label Colors")]
    [SerializeField] private Color player1LabelColor = new Color(0.42f, 0.19f, 0.16f, 1.00f);
    [SerializeField] private Color player2LabelColor = new Color(0.55f, 0.33f, 0.20f, 1.00f);
    [SerializeField] private Color player3LabelColor = new Color(0.62f, 0.47f, 0.24f, 1.00f);
    [SerializeField] private Color player4LabelColor = new Color(0.25f, 0.16f, 0.10f, 1.00f);

    private int totalPlayers;
    private int currentPlayerIndex = 0;
    private int selectedHeroIndex = -1;
    private int[] playerHeroSelections;
    private readonly Dictionary<Button, Color> originalButtonColors = new Dictionary<Button, Color>();
    private readonly Dictionary<int, TMP_Text> heroOwnerTextsByIndex = new Dictionary<int, TMP_Text>();

    void Start()
    {
        // Hide panel initially
        if (panelChooseHero != null)
        {
            panelChooseHero.SetActive(false);
        }

        // Cache original button colors
        CacheButtonColor(hero1Button);
        CacheButtonColor(hero2Button);
        CacheButtonColor(hero3Button);
        CacheButtonColor(hero4Button);

        // Setup button listeners
        if (hero1Button != null)
            hero1Button.onClick.AddListener(() => OnHeroButtonClicked(0));
        if (hero2Button != null)
            hero2Button.onClick.AddListener(() => OnHeroButtonClicked(1));
        if (hero3Button != null)
            hero3Button.onClick.AddListener(() => OnHeroButtonClicked(2));
        if (hero4Button != null)
            hero4Button.onClick.AddListener(() => OnHeroButtonClicked(3));
        if (selectButton != null)
            selectButton.onClick.AddListener(OnSelectButtonClicked);

        CacheHeroOwnerTexts();
        UpdateHeroOwnerLabels();
    }

    public void StartHeroSelection(int playerCount)
    {
        totalPlayers = playerCount;
        currentPlayerIndex = 0;
        playerHeroSelections = new int[totalPlayers];
        
        // Initialize all selections to -1 (no selection)
        for (int i = 0; i < totalPlayers; i++)
        {
            playerHeroSelections[i] = -1;
        }

        // Show panel and update UI
        if (panelChooseHero != null)
        {
            panelChooseHero.SetActive(true);
        }
        
        UpdateUI();
        ResetHeroButtonHighlights();
        UpdateHeroAvailability();
        UpdateHeroOwnerLabels();
    }

    private void OnHeroButtonClicked(int heroIndex)
    {
        selectedHeroIndex = heroIndex;
        UpdateHeroButtonHighlights(heroIndex);
        UpdateHeroOwnerLabels();
        Debug.Log($"Player {currentPlayerIndex + 1} selected Hero {heroIndex + 1}");
    }

    private void OnSelectButtonClicked()
    {
        if (selectedHeroIndex < 0)
        {
            Debug.LogWarning("Please select a hero first!");
            return;
        }

        // Store the selected hero for current player
        playerHeroSelections[currentPlayerIndex] = selectedHeroIndex;
        Debug.Log($"Player {currentPlayerIndex + 1} confirmed Hero {selectedHeroIndex + 1}");

        // Move to next player or finish
        currentPlayerIndex++;
        
        if (currentPlayerIndex < totalPlayers)
        {
            // Next player's turn
            selectedHeroIndex = -1;
            UpdateUI();
            ResetHeroButtonHighlights();
            UpdateHeroAvailability();
            UpdateHeroOwnerLabels();
        }
        else
        {
            UpdateHeroOwnerLabels();
            // All players have selected, save and go to game
            SaveSelectionsAndStartGame();
        }
    }

    private void UpdateUI()
    {
        if (pilihHeroText != null)
        {
            pilihHeroText.text = $"Player {currentPlayerIndex + 1}, Pilih Hero!";
        }
    }

    private void UpdateHeroButtonHighlights(int selectedIndex)
    {
        // Reset all button colors
        ResetButtonColor(hero1Button);
        ResetButtonColor(hero2Button);
        ResetButtonColor(hero3Button);
        ResetButtonColor(hero4Button);

        UpdateHeroAvailability();

        // Highlight selected button
        Button selectedButton = null;
        switch (selectedIndex)
        {
            case 0: selectedButton = hero1Button; break;
            case 1: selectedButton = hero2Button; break;
            case 2: selectedButton = hero3Button; break;
            case 3: selectedButton = hero4Button; break;
        }

        if (selectedButton != null)
        {
            HighlightButton(selectedButton);
        }
    }

    private void ResetHeroButtonHighlights()
    {
        ResetButtonColor(hero1Button);
        ResetButtonColor(hero2Button);
        ResetButtonColor(hero3Button);
        ResetButtonColor(hero4Button);
    }

    private void UpdateHeroAvailability()
    {
        SetHeroAvailability(hero1Button, 0);
        SetHeroAvailability(hero2Button, 1);
        SetHeroAvailability(hero3Button, 2);
        SetHeroAvailability(hero4Button, 3);
    }

    private void SetHeroAvailability(Button button, int heroIndex)
    {
        if (button == null)
        {
            return;
        }

        bool taken = IsHeroTakenByPreviousPlayers(heroIndex);
        button.interactable = !taken;

        if (taken)
        {
            ApplyDarken(button, takenDarkenFactor);
        }
        else
        {
            ResetButtonColor(button);
        }
    }

    private bool IsHeroTakenByPreviousPlayers(int heroIndex)
    {
        if (playerHeroSelections == null)
        {
            return false;
        }

        int maxIndex = Mathf.Clamp(currentPlayerIndex, 0, playerHeroSelections.Length);
        for (int i = 0; i < maxIndex; i++)
        {
            if (playerHeroSelections[i] == heroIndex)
            {
                return true;
            }
        }

        return false;
    }

    private void ResetButtonColor(Button button)
    {
        if (button == null) return;

        Image image = button.GetComponent<Image>();
        if (image == null) return;

        if (originalButtonColors.TryGetValue(button, out Color originalColor))
        {
            image.color = originalColor;
        }
    }

    private void HighlightButton(Button button)
    {
        if (button == null) return;

        Image image = button.GetComponent<Image>();
        if (image == null) return;

        if (!originalButtonColors.TryGetValue(button, out Color originalColor))
        {
            originalColor = image.color;
            originalButtonColors[button] = originalColor;
        }

        ApplyDarken(button, selectedDarkenFactor);
    }

    private void ApplyDarken(Button button, float factorValue)
    {
        if (button == null) return;

        Image image = button.GetComponent<Image>();
        if (image == null) return;

        if (!originalButtonColors.TryGetValue(button, out Color originalColor))
        {
            originalColor = image.color;
            originalButtonColors[button] = originalColor;
        }

        float factor = Mathf.Clamp01(factorValue);
        image.color = new Color(
            originalColor.r * factor,
            originalColor.g * factor,
            originalColor.b * factor,
            originalColor.a
        );
    }

    private void CacheButtonColor(Button button)
    {
        if (button == null) return;

        Image image = button.GetComponent<Image>();
        if (image == null) return;

        if (!originalButtonColors.ContainsKey(button))
        {
            originalButtonColors.Add(button, image.color);
        }
    }

    private void CacheHeroOwnerTexts()
    {
        heroOwnerTextsByIndex.Clear();
        heroOwnerTextsByIndex[0] = hero1OwnerText;
        heroOwnerTextsByIndex[1] = hero2OwnerText;
        heroOwnerTextsByIndex[2] = hero3OwnerText;
        heroOwnerTextsByIndex[3] = hero4OwnerText;
    }

    private void UpdateHeroOwnerLabels()
    {
        for (int heroIndex = 0; heroIndex < 4; heroIndex++)
        {
            TMP_Text ownerText = GetHeroOwnerText(heroIndex);
            if (ownerText == null)
            {
                continue;
            }

            int confirmedOwner = FindConfirmedOwnerForHero(heroIndex);
            if (confirmedOwner >= 0)
            {
                ownerText.text = $"P{confirmedOwner + 1}";
                ownerText.color = GetPlayerLabelColor(confirmedOwner);
                continue;
            }

            bool isCurrentPreview = selectedHeroIndex == heroIndex && currentPlayerIndex < totalPlayers;
            ownerText.text = isCurrentPreview ? $"P{currentPlayerIndex + 1}" : string.Empty;
            if (isCurrentPreview)
            {
                ownerText.color = GetPlayerLabelColor(currentPlayerIndex);
            }
        }
    }

    private TMP_Text GetHeroOwnerText(int heroIndex)
    {
        if (heroOwnerTextsByIndex.TryGetValue(heroIndex, out TMP_Text text))
        {
            return text;
        }

        return null;
    }

    private int FindConfirmedOwnerForHero(int heroIndex)
    {
        if (playerHeroSelections == null)
        {
            return -1;
        }

        int maxPlayerIndex = Mathf.Clamp(currentPlayerIndex, 0, playerHeroSelections.Length);
        for (int playerIndex = 0; playerIndex < maxPlayerIndex; playerIndex++)
        {
            if (playerHeroSelections[playerIndex] == heroIndex)
            {
                return playerIndex;
            }
        }

        return -1;
    }

    private Color GetPlayerLabelColor(int playerIndex)
    {
        switch (playerIndex)
        {
            case 0: return player1LabelColor;
            case 1: return player2LabelColor;
            case 2: return player3LabelColor;
            case 3: return player4LabelColor;
            default: return Color.white;
        }
    }

    private void SaveSelectionsAndStartGame()
    {
        // Save each player's hero selection
        for (int i = 0; i < totalPlayers; i++)
        {
            PlayerPrefs.SetInt($"Player{i}_Hero", playerHeroSelections[i]);
        }
        PlayerPrefs.Save();

        Debug.Log("All hero selections saved. Starting game...");

        // Load game scene
        SceneManager.LoadScene("GameScene");
    }

    // Public method to get hero sprite by index (useful for testing)
    public Sprite GetHeroSprite(int heroIndex)
    {
        switch (heroIndex)
        {
            case 0: return hero1Sprite;
            case 1: return hero2Sprite;
            case 2: return hero3Sprite;
            case 3: return hero4Sprite;
            default: return null;
        }
    }
}
