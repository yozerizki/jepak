using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class DiceRollController : MonoBehaviour
{
    public GameTurnManager turnManager;
    public ChallengeManager challengeManager;
    public Button rollButton;

    [Header("Dice 3D Animation")]
    [SerializeField] private GameObject dice3DObject;
    [SerializeField] private float diceRotationSpeed = 720f;
    [SerializeField] private float diceRotationDuration = 1f;

    private PlayerMovement currentPlayer;
    private bool turnInProgress = false;
    private Coroutine diceAnimationCoroutine;

    void OnEnable()
    {
        if (challengeManager == null)
        {
            challengeManager = FindObjectOfType<ChallengeManager>();
        }

        if (challengeManager != null)
        {
            challengeManager.ChallengeCompleted += OnChallengeCompleted;
        }

        if (turnManager != null)
        {
            turnManager.TurnChanged += OnTurnChanged;
        }

        SyncCurrentPlayer();
    }

    void OnDisable()
    {
        if (challengeManager != null)
        {
            challengeManager.ChallengeCompleted -= OnChallengeCompleted;
        }

        if (turnManager != null)
        {
            turnManager.TurnChanged -= OnTurnChanged;
        }

        UnsubscribeCurrentPlayer();
    }

    public void RollDice()
    {
        if (currentPlayer == null || currentPlayer.IsMoving || turnInProgress)
        {
            return;
        }

        if (challengeManager == null)
        {
            challengeManager = FindObjectOfType<ChallengeManager>();
        }

        if (challengeManager != null && challengeManager.IsChallengeActive)
        {
            return;
        }

        turnInProgress = true;
        SetRollButtonVisible(false);
        StartCoroutine(RollDiceSequence());
    }

    IEnumerator RollDiceSequence()
    {
        int diceRoll = UnityEngine.Random.Range(1, 7);
        Debug.Log("Rolled: " + diceRoll);
        
        // Animate dice roll and WAIT for it to complete
        yield return AnimateDiceRoll(diceRoll);
        
        // Now move the player after animation finishes
        if (currentPlayer != null)
        {
            currentPlayer.MovePlayer(diceRoll);
        }
    }



    void OnMoveCompleted()
    {
        if (turnManager != null)
        {
            turnManager.AdvanceTurn();
        }

        // Check if challenge will activate after a brief delay
        StartCoroutine(CheckChallengeAfterMove());
    }

    IEnumerator CheckChallengeAfterMove()
    {
        // Wait a frame for challenge to potentially activate
        yield return new WaitForEndOfFrame();
        yield return new WaitForSeconds(0.1f);

        // If no challenge is active, re-enable button
        if (challengeManager == null || !challengeManager.IsChallengeActive)
        {
            turnInProgress = false;
            SetRollButtonVisible(true);
        }
        // Otherwise, button will be re-enabled when challenge completes
    }

    void OnChallengeCompleted(PlayerMovement player)
    {
        // Re-enable button after challenge is done
        turnInProgress = false;
        SetRollButtonVisible(true);
    }

    void OnTurnChanged(PlayerMovement playerMovement)
    {
        SetCurrentPlayer(playerMovement);
    }

    void SyncCurrentPlayer()
    {
        if (turnManager == null)
        {
            return;
        }

        SetCurrentPlayer(turnManager.GetCurrentPlayerMovement());
    }

    void SetCurrentPlayer(PlayerMovement playerMovement)
    {
        UnsubscribeCurrentPlayer();
        currentPlayer = playerMovement;
        turnInProgress = false;
        SetRollButtonVisible(true);
        if (currentPlayer != null)
        {
            currentPlayer.MoveCompleted += OnMoveCompleted;
        }

        if (currentPlayer != null && currentPlayer.IsFinished)
        {
            SetRollButtonVisible(false);
            StartCoroutine(SkipFinishedPlayerTurn());
        }
    }

    IEnumerator SkipFinishedPlayerTurn()
    {
        yield return null;

        if (turnManager == null)
        {
            yield break;
        }

        if (turnManager.AreAllPlayersFinished())
        {
            TryShowGameOver();
            yield break;
        }

        turnManager.AdvanceTurn();
    }

    void TryShowGameOver()
    {
        if (challengeManager == null)
        {
            challengeManager = FindObjectOfType<ChallengeManager>();
        }

        if (challengeManager == null)
        {
            return;
        }

        SetRollButtonVisible(false);
        string winnerName = "Player 1";
        if (turnManager != null)
        {
            string scoreWinner = turnManager.GetWinnerNameByScore();
            if (!string.IsNullOrEmpty(scoreWinner))
            {
                winnerName = scoreWinner;
            }
        }
        challengeManager.ShowGameOver(winnerName);
    }

    void UnsubscribeCurrentPlayer()
    {
        if (currentPlayer != null)
        {
            currentPlayer.MoveCompleted -= OnMoveCompleted;
        }
    }

    void SetRollButtonVisible(bool isVisible)
    {
        if (rollButton != null)
        {
            rollButton.gameObject.SetActive(isVisible);
        }
    }

    IEnumerator AnimateDiceRoll(int finalValue)
    {
        if (dice3DObject == null)
        {
            yield break;
        }

        Vector3 originalScale = dice3DObject.transform.localScale;
        Vector3 originalPosition = dice3DObject.transform.position;
        Quaternion originalRotation = dice3DObject.transform.rotation;
        
        float elapsed = 0f;
        
        // Random tumbling rotation with scale pulse
        while (elapsed < diceRotationDuration)
        {
            float t = elapsed / diceRotationDuration;
            
            // Constant rotation in all axes
            dice3DObject.transform.Rotate(
                diceRotationSpeed * Time.deltaTime,
                diceRotationSpeed * Time.deltaTime * 1.3f,
                diceRotationSpeed * Time.deltaTime * 0.7f,
                Space.World
            );
            
            // Pulsing scale effect
            float scaleMultiplier = 1f + Mathf.Sin(t * Mathf.PI * 4f) * 0.15f;
            dice3DObject.transform.localScale = originalScale * scaleMultiplier;
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // Reset scale
        dice3DObject.transform.localScale = originalScale;

        // Snap to final rotation showing the rolled number
        Vector3 finalRotation = GetDiceRotationForValue(finalValue);
        
        float snapDuration = 0.3f;
        float snapElapsed = 0f;
        Quaternion startRotation = dice3DObject.transform.rotation;
        Quaternion targetRotation = Quaternion.Euler(finalRotation);
        
        while (snapElapsed < snapDuration)
        {
            snapElapsed += Time.deltaTime;
            float t = snapElapsed / snapDuration;
            dice3DObject.transform.rotation = Quaternion.Lerp(startRotation, targetRotation, t);
            yield return null;
        }
        
        dice3DObject.transform.rotation = targetRotation;
    }

    Vector3 GetDiceRotationForValue(int value)
    {
        // Rotations based on actual dice model
        switch (value)
        {
            case 1: return new Vector3(180f, 0f, 0f);
            case 2: return new Vector3(270f, 0f, 0f);
            case 3: return new Vector3(0f, 270f, 0f);
            case 4: return new Vector3(0f, 90f, 0f);
            case 5: return new Vector3(90f, 0f, 0f);
            case 6: return new Vector3(0f, 0f, 0f);
            default: return Vector3.zero;
        }
    }
}
