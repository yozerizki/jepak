using UnityEngine;

public class PlayerScore : MonoBehaviour
{
    private int score = 0;

    public int Score
    {
        get { return score; }
    }

    public void AddScore(int points)
    {
        if (points > 0)
        {
            score += points;
            Debug.Log($"Score updated: {score}");
        }
    }

    public void ResetScore()
    {
        score = 0;
    }
}
