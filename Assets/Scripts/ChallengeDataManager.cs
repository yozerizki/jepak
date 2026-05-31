using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NKRIQuestion
{
    public string question;
}

[System.Serializable]
public class QuestionOption
{
    public string text;
}

[System.Serializable]
public class SoalQuestion
{
    public string question;
    public List<QuestionOption> options = new List<QuestionOption>();
    public int correctIndex;
}

[System.Serializable]
public class PancasilaAnswerOption
{
    public string text;
    public bool isCorrect;
}

[System.Serializable]
public class PancasilaTile
{
    public int tileNumber;
    public string silaText;
    public List<string> correctAnswers = new List<string>();
    public List<string> wrongAnswers = new List<string>();
}

public class ChallengeDataManager : MonoBehaviour
{
    [Header("Prompt Soal Source")]
    [SerializeField] private bool loadFromPromptSoalMarkdown = true;
    [SerializeField] private TextAsset promptSoalMarkdown;

    [SerializeField] private List<NKRIQuestion> nkriQuestions = new List<NKRIQuestion>();
    [SerializeField] private List<SoalQuestion> soalQuestions = new List<SoalQuestion>();
    
    [SerializeField] private PancasilaTile pancasila5;
    [SerializeField] private PancasilaTile pancasila6;
    [SerializeField] private PancasilaTile pancasila13;
    [SerializeField] private PancasilaTile pancasila20;
    [SerializeField] private PancasilaTile pancasila23;

    private static ChallengeDataManager instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            TryLoadFromPromptSoal();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void TryLoadFromPromptSoal()
    {
        if (!loadFromPromptSoalMarkdown || promptSoalMarkdown == null)
        {
            return;
        }

        if (!PromptSoalParser.TryParse(promptSoalMarkdown.text, out List<SoalQuestion> parsedSoal, out List<NKRIQuestion> parsedNkri))
        {
            Debug.LogWarning("ChallengeDataManager: gagal parse promptsoal markdown.");
            return;
        }

        if (parsedSoal.Count > 0)
        {
            soalQuestions = parsedSoal;
        }

        if (parsedNkri.Count > 0)
        {
            nkriQuestions = parsedNkri;
        }
    }

    public NKRIQuestion GetRandomNKRIQuestion()
    {
        if (nkriQuestions.Count == 0)
        {
            return null;
        }
        return nkriQuestions[Random.Range(0, nkriQuestions.Count)];
    }

    public SoalQuestion GetRandomSoalQuestion()
    {
        if (soalQuestions.Count == 0)
        {
            return null;
        }
        return soalQuestions[Random.Range(0, soalQuestions.Count)];
    }

    public PancasilaTile GetPancasilaTile(int tileNumber)
    {
        switch (tileNumber)
        {
            case 5: return pancasila5;
            case 6: return pancasila6;
            case 13: return pancasila13;
            case 20: return pancasila20;
            case 23: return pancasila23;
            default: return null;
        }
    }
}
