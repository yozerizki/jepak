using System;
using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    public Transform[] tiles;
    public float moveSpeed = 5f;

    private Vector3 positionOffset = Vector3.zero;
    private float stackOffset = 0.06f;
    private int playerNumber = 1;

    private bool isFinished = false;
    private static int finishedCount = 0;
    private static string firstFinisherName = string.Empty;

    private static readonly System.Collections.Generic.List<PlayerMovement> activePlayers =
        new System.Collections.Generic.List<PlayerMovement>();

    private int currentTileIndex = 0;
    private bool isMoving = false;
    private bool challengeTriggered = false;
    private ChallengeManager activeChallengeManager;

    public event Action MoveCompleted;

    public bool IsMoving
    {
        get { return isMoving; }
    }

    public int CurrentTileNumber
    {
        get { return currentTileIndex + 1; }
    }

    public bool IsFinished
    {
        get { return isFinished; }
    }

    public static string FirstFinisherName
    {
        get { return firstFinisherName; }
    }

    public void SetStackOffset(float offset)
    {
        stackOffset = Mathf.Max(0f, offset);
    }

    public void SetPlayerNumber(int number)
    {
        playerNumber = Mathf.Max(1, number);
    }

    // Ladders: tile index -> destination tile index (0-based)
    private System.Collections.Generic.Dictionary<int, int> ladders = new System.Collections.Generic.Dictionary<int, int>()
    {
        { 3, 17 },  // Tile 4 -> Tile 18
        { 13, 21 }  // Tile 14 -> Tile 22
    };

    // Snakes: tile index -> destination tile index (0-based)
    private System.Collections.Generic.Dictionary<int, int> snakes = new System.Collections.Generic.Dictionary<int, int>()
    {
        { 10, 2 },  // Tile 11 -> Tile 3
        { 23, 17 }  // Tile 24 -> Tile 18
    };

    public void Initialize(Transform[] newTiles, int startIndex)
    {
        tiles = newTiles;
        if (tiles == null || tiles.Length == 0)
        {
            currentTileIndex = 0;
            return;
        }

        isFinished = false;
        currentTileIndex = Mathf.Clamp(startIndex, 0, tiles.Length - 1);
        UpdateStackOffsetsForTile(currentTileIndex);
        transform.position = GetTilePositionWithOffset(currentTileIndex);
    }

    public void MovePlayer(int diceRoll)
    {
        if (isFinished)
        {
            MoveCompleted?.Invoke();
            return;
        }

        if (!isMoving)
            StartCoroutine(MoveSteps(diceRoll));
    }

    IEnumerator MoveSteps(int steps)
    {
        isMoving = true;

        for (int i = 0; i < steps; i++)
        {
            if (currentTileIndex < tiles.Length - 1)
            {
                currentTileIndex++;
                yield return StartCoroutine(MoveToPosition(tiles[currentTileIndex].position));
            }
        }

        isMoving = false;

        // Check for ladders or snakes
        yield return StartCoroutine(CheckForLadderOrSnakeAndChallenge());
        if (!challengeTriggered)
        {
            MoveCompleted?.Invoke();
        }
        challengeTriggered = false;
        UpdateStackOffsetsForTile(currentTileIndex);
    }

    IEnumerator CheckForLadderOrSnakeAndChallenge()
    {
        // Check ladder
        if (ladders.ContainsKey(currentTileIndex))
        {
            int destination = ladders[currentTileIndex];
            Debug.Log($"Ladder! Moving from tile {currentTileIndex + 1} to tile {destination + 1}");
            yield return StartCoroutine(ShowMovementCard(true, destination + 1));
            currentTileIndex = destination;
            yield return StartCoroutine(MoveToPosition(tiles[currentTileIndex].position));
        }
        // Check snake
        else if (snakes.ContainsKey(currentTileIndex))
        {
            int destination = snakes[currentTileIndex];
            Debug.Log($"Snake! Moving from tile {currentTileIndex + 1} to tile {destination + 1}");
            yield return StartCoroutine(ShowMovementCard(false, destination + 1));
            currentTileIndex = destination;
            yield return StartCoroutine(MoveToPosition(tiles[currentTileIndex].position));
        }

        if (HandleReachedFinish())
        {
            yield break;
        }

        // Trigger challenge if tile has tag
        challengeTriggered = TriggerChallenge();
    }

    bool TriggerChallenge()
    {
        if (tiles == null || currentTileIndex < 0 || currentTileIndex >= tiles.Length)
        {
            Debug.LogWarning("TriggerChallenge: Invalid tile index");
            return false;
        }

        GameObject currentTile = tiles[currentTileIndex].gameObject;
        string tileTag = currentTile.tag;

        Debug.Log($"Current tile: {currentTile.name}, Tag: {tileTag}");

        if (tileTag == "kartu_nkri" || tileTag == "kartu_soal" || tileTag == "pancasila")
        {
            ChallengeManager challengeManager = FindObjectOfType<ChallengeManager>();
            if (challengeManager != null)
            {
                Debug.Log($"Calling ShowChallenge with tag: {tileTag}, tileNumber: {CurrentTileNumber}");
                challengeManager.ShowChallenge(tileTag, CurrentTileNumber, this);
                activeChallengeManager = challengeManager;
                challengeManager.ChallengeCompleted += OnChallengeCompleted;
                return true;
            }
            else
            {
                Debug.LogWarning("ChallengeManager not found in scene!");
            }
        }
        else
        {
            Debug.Log($"Tile {currentTile.name} has no challenge (tag: {tileTag})");
        }

        return false;
    }

    void OnChallengeCompleted(PlayerMovement player)
    {
        if (player != this)
        {
            return;
        }

        if (activeChallengeManager != null)
        {
            activeChallengeManager.ChallengeCompleted -= OnChallengeCompleted;
            activeChallengeManager = null;
        }

        MoveCompleted?.Invoke();
    }

    IEnumerator MoveToPosition(Vector3 target)
    {
        Vector3 adjustedTarget = target + positionOffset;
        while (Vector3.Distance(transform.position, adjustedTarget) > 0.05f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                adjustedTarget,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        transform.position = adjustedTarget;
    }

    public static void ResetFinishOrder()
    {
        finishedCount = 0;
        firstFinisherName = string.Empty;
    }

    IEnumerator ShowMovementCard(bool isLadder, int destinationTile)
    {
        ChallengeManager challengeManager = FindObjectOfType<ChallengeManager>();
        if (challengeManager == null)
        {
            yield break;
        }

        bool cardDismissed = false;

        System.Action<PlayerMovement> onCompleted = null;
        onCompleted = (p) =>
        {
            if (p == this)
            {
                cardDismissed = true;
            }
        };

        challengeManager.ChallengeCompleted += onCompleted;

        string verb = isLadder ? "Apersepsi. Naik" : "Refleksi. Turun";
        string message = $"{verb} ke kotak {destinationTile}";
        challengeManager.ShowMovementNotification(message, isLadder, this);

        yield return new WaitUntil(() => cardDismissed);

        challengeManager.ChallengeCompleted -= onCompleted;
    }

    private bool HandleReachedFinish()
    {
        if (tiles == null || tiles.Length == 0)
        {
            return false;
        }

        if (currentTileIndex != tiles.Length - 1)
        {
            return false;
        }

        if (!isFinished)
        {
            isFinished = true;
            finishedCount++;
            int awardedPoints = 0;

            if (finishedCount == 1)
            {
                firstFinisherName = "Player " + playerNumber;
            }

            switch (finishedCount)
            {
                case 1:
                    awardedPoints = 25;
                    break;
                case 2:
                    awardedPoints = 12;
                    break;
                case 3:
                    awardedPoints = 5;
                    break;
                default:
                    awardedPoints = 0;
                    break;
            }

            if (awardedPoints > 0 && TryGetComponent<PlayerScore>(out PlayerScore scoreComponent))
            {
                scoreComponent.AddScore(awardedPoints);
            }
        }

        return true;
    }

    void OnEnable()
    {
        if (!activePlayers.Contains(this))
        {
            activePlayers.Add(this);
        }
    }

    void OnDisable()
    {
        activePlayers.Remove(this);
    }

    void OnDestroy()
    {
        activePlayers.Remove(this);
    }

    private void UpdateStackOffsetsForTile(int tileIndex)
    {
        if (tiles == null || tileIndex < 0 || tileIndex >= tiles.Length)
        {
            return;
        }

        int sameTileCount = 0;
        for (int i = 0; i < activePlayers.Count; i++)
        {
            if (activePlayers[i] != null && activePlayers[i].currentTileIndex == tileIndex)
            {
                sameTileCount++;
            }
        }

        for (int i = 0; i < activePlayers.Count; i++)
        {
            PlayerMovement player = activePlayers[i];
            if (player == null || player.currentTileIndex != tileIndex)
            {
                continue;
            }

            if (sameTileCount <= 1)
            {
                player.positionOffset = Vector3.zero;
            }
            else
            {
                player.positionOffset = player.GetOffsetForPlayerNumber();
            }

            player.SnapToCurrentTile();
        }
    }

    private Vector3 GetOffsetForPlayerNumber()
    {
        switch (playerNumber)
        {
            case 1:
                return new Vector3(-stackOffset, stackOffset, 0f); // left top
            case 2:
                return new Vector3(stackOffset, -stackOffset, 0f); // right bottom
            case 3:
                return new Vector3(-stackOffset, -stackOffset, 0f); // left bottom
            case 4:
                return new Vector3(stackOffset, stackOffset, 0f); // right top
            default:
                return Vector3.zero;
        }
    }

    private void SnapToCurrentTile()
    {
        if (tiles == null || currentTileIndex < 0 || currentTileIndex >= tiles.Length)
        {
            return;
        }

        transform.position = GetTilePositionWithOffset(currentTileIndex);
    }

    private Vector3 GetTilePositionWithOffset(int tileIndex)
    {
        if (tiles == null || tileIndex < 0 || tileIndex >= tiles.Length)
        {
            return transform.position;
        }

        return tiles[tileIndex].position + positionOffset;
    }

    
}
