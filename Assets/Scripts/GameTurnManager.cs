using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameTurnManager : MonoBehaviour
{
    [Tooltip("Assign a TMP Text component here.")]
    public TMP_Text playerTurnText;

    public int defaultPlayerCount = 1;

    private int playerCount = 1;
    private int currentPlayerIndex = 0;
    private List<PlayerMovement> players = new List<PlayerMovement>();
    private bool warnedMissingText = false;

    public event Action<PlayerMovement> TurnChanged;

    void Start()
    {
        playerCount = Mathf.Max(1, PlayerPrefs.GetInt("PlayerCount", defaultPlayerCount));
        currentPlayerIndex = 0;
        UpdateTurnLabel();
        NotifyTurnChanged();
    }

    public void RegisterPlayers(List<PlayerMovement> newPlayers)
    {
        players = newPlayers ?? new List<PlayerMovement>();

        playerCount = Mathf.Max(1, PlayerPrefs.GetInt("PlayerCount", defaultPlayerCount));
        if (players.Count > 0)
        {
            playerCount = Mathf.Min(playerCount, players.Count);
        }

        currentPlayerIndex = 0;
        UpdateTurnLabel();
        NotifyTurnChanged();
    }

    public void AdvanceTurn()
    {
        if (playerCount <= 0)
        {
            return;
        }

        currentPlayerIndex = (currentPlayerIndex + 1) % playerCount;
        UpdateTurnLabel();
        NotifyTurnChanged();
    }

    public int GetCurrentPlayerNumber()
    {
        return currentPlayerIndex + 1;
    }

    public PlayerMovement GetCurrentPlayerMovement()
    {
        if (players == null || players.Count == 0)
        {
            return null;
        }

        if (currentPlayerIndex < 0 || currentPlayerIndex >= players.Count)
        {
            return null;
        }

        return players[currentPlayerIndex];
    }

    public string GetWinnerNameByScore()
    {
        if (players == null || players.Count == 0)
        {
            return string.Empty;
        }

        int bestIndex = -1;
        int bestScore = int.MinValue;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerMovement player = players[i];
            if (player == null)
            {
                continue;
            }

            int score = 0;
            if (player.TryGetComponent<PlayerScore>(out PlayerScore scoreComponent))
            {
                score = scoreComponent.Score;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }

        if (bestIndex < 0)
        {
            return string.Empty;
        }

        return "Player " + (bestIndex + 1);
    }

    public bool AreAllPlayersFinished()
    {
        if (players == null || players.Count == 0)
        {
            return true;
        }

        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] != null && !players[i].IsFinished)
            {
                return false;
            }
        }

        return true;
    }

    void UpdateTurnLabel()
    {
        string label = "Player " + (currentPlayerIndex + 1) + " Turn";
        SetText(label);
    }

    void SetText(string value)
    {
        if (playerTurnText == null)
        {
            if (!warnedMissingText)
            {
                Debug.LogWarning("PlayerTurnText is not assigned on GameTurnManager.");
                warnedMissingText = true;
            }
            return;
        }

        playerTurnText.text = value;
    }

    void NotifyTurnChanged()
    {
        PlayerMovement currentPlayer = GetCurrentPlayerMovement();
        TurnChanged?.Invoke(currentPlayer);
    }
}
