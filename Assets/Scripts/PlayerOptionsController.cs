using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerOptionsController : MonoBehaviour
{
    [SerializeField] private HeroSelectionManager heroSelectionManager;

    public void OnSelectPlayers(int playerCount)
    {
        int clampedCount = Mathf.Max(1, playerCount);
        PlayerPrefs.SetInt("PlayerCount", clampedCount);
        PlayerPrefs.Save();
        
        // Instead of loading game scene directly, start hero selection
        if (heroSelectionManager != null)
        {
            heroSelectionManager.StartHeroSelection(clampedCount);
        }
        else
        {
            Debug.LogWarning("HeroSelectionManager not assigned! Loading game directly...");
            SceneManager.LoadScene("GameScene");
        }
    }
}
