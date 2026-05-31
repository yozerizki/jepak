using TMPro;
using UnityEngine;

public class PanelScoreEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private bool useAutoSizing = true;
    [SerializeField] private float fixedFontSize = 40f;
    [SerializeField] private float minFontSize = 18f;
    [SerializeField] private float maxFontSize = 72f;

    void Awake()
    {
        if (scoreText == null)
        {
            scoreText = GetComponentInChildren<TMP_Text>(true);
        }

        ConfigureAutoSize();
    }

    void ConfigureAutoSize()
    {
        if (scoreText == null)
        {
            return;
        }

        scoreText.enableAutoSizing = useAutoSizing;
        if (useAutoSizing)
        {
            scoreText.fontSizeMin = minFontSize;
            scoreText.fontSizeMax = maxFontSize;
            return;
        }

        scoreText.fontSize = fixedFontSize;
    }

    public void SetScore(int playerNumber, int score)
    {
        if (scoreText == null)
        {
            return;
        }

        scoreText.text = "Player " + playerNumber + ": " + score;
    }
}
