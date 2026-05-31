using System;
using System.Collections.Generic;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class ChallengeManager : MonoBehaviour
{
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text[] answerTexts = new TMP_Text[4];
    [SerializeField] private Button[] answerButtons = new Button[4];
    [SerializeField] private ChallengeDataManager challengeData;
    [SerializeField] private TMP_Text jenisKartuText;
    
    [SerializeField] private GameObject panelKartu;
    [SerializeField] private Animator panelKartuAnimator;
    
    [SerializeField] private GameObject panelAfterAnswer;
    [SerializeField] private Animator panelAfterAnswerAnimator;
    [SerializeField] private TMP_Text teksInfo;

    private bool answerSelected = false;
    private int correctAnswerIndex = -1;
    private PlayerMovement currentPlayer;
    private bool isChallengeActive = false;
    private bool previousSendNavigationEvents = true;
    private bool isNkriChallenge = false;
    private bool isMovementNotification = false;
    private bool isGameOver = false;

    public bool IsChallengeActive
    {
        get { return isChallengeActive; }
    }

    public event Action<PlayerMovement> ChallengeCompleted;

    void OnEnable()
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] != null)
            {
                int index = i;
                answerButtons[i].onClick.AddListener(() => OnAnswerSelected(index));
            }
        }
    }

    void OnDisable()
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] != null)
            {
                answerButtons[i].onClick.RemoveAllListeners();
            }
        }
    }

    public void ShowChallenge(string tileTag, int tileNumber, PlayerMovement player = null)
    {
        Debug.Log($"ShowChallenge called: tag={tileTag}, tileNumber={tileNumber}");
        
        answerSelected = false;
        currentPlayer = player;
        isChallengeActive = true;
        isNkriChallenge = tileTag == "kartu_nkri";
        isGameOver = false;
        gameObject.SetActive(true);
        if (panelKartu != null)
        {
            panelKartu.SetActive(true);
        }
        if (panelAfterAnswer != null)
        {
            panelAfterAnswer.SetActive(false);
        }

        if (EventSystem.current != null)
        {
            previousSendNavigationEvents = EventSystem.current.sendNavigationEvents;
            EventSystem.current.sendNavigationEvents = false;
            EventSystem.current.SetSelectedGameObject(null);
        }

        UpdateJenisKartuTitle(tileTag);

        if (tileTag == "kartu_nkri")
        {
            Debug.Log("Setting up NKRI challenge");
            ShowNKRIChallenge();
        }
        else if (tileTag == "kartu_soal")
        {
            Debug.Log("Setting up Soal challenge");
            ShowSoalChallenge();
        }
        else if (tileTag == "pancasila")
        {
            Debug.Log("Setting up Pancasila challenge");
            ShowPancasilaChallenge(tileNumber);
        }

        // Disable all answer buttons initially
        SetAnswerButtonsInteractable(false);

        // Trigger FlyInZoom animation immediately
        Debug.Log("Starting FlyInZoom animation");
        if (panelKartuAnimator != null)
        {
            panelKartuAnimator.SetTrigger("FlyInZoom");
            // Enable buttons after animation completes
            StartCoroutine(EnableButtonsAfterAnimation());
        }
        else
        {
            // If no animator, enable immediately
            SetAnswerButtonsInteractable(true);
        }
    }

    IEnumerator EnableButtonsAfterAnimation()
    {
        // Wait for the FlyInZoom animation to complete
        // Adjust this duration based on your animation length
        yield return new WaitForSeconds(2.5f);
        
        SetAnswerButtonsInteractable(true);
    }

    void SetAnswerButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] != null && answerButtons[i].gameObject.activeSelf)
            {
                answerButtons[i].interactable = interactable;
            }
        }
    }

    void ShowNKRIChallenge()
    {
        if (challengeData == null)
        {
            return;
        }

        NKRIQuestion question = challengeData.GetRandomNKRIQuestion();
        if (question == null)
        {
            Debug.LogWarning("No NKRI question available");
            return;
        }

        questionText.text = question.question;

        correctAnswerIndex = -1;

        // NKRI hanya menampilkan pertanyaan, tidak ada pilihan jawaban
        for (int i = 0; i < answerTexts.Length; i++)
        {
            bool isCloseOption = i == 3;
            if (answerTexts[i] != null)
            {
                if (isCloseOption)
                {
                    answerTexts[i].text = "close";
                }
                answerTexts[i].gameObject.SetActive(isCloseOption);
            }
            if (answerButtons[i] != null)
            {
                answerButtons[i].gameObject.SetActive(isCloseOption);
            }
        }
    }

    void ShowSoalChallenge()
    {
        if (challengeData == null)
        {
            return;
        }

        SoalQuestion question = challengeData.GetRandomSoalQuestion();
        if (question == null)
        {
            Debug.LogWarning("No Soal question available");
            return;
        }

        questionText.text = question.question;
        correctAnswerIndex = question.correctIndex;

        for (int i = 0; i < answerTexts.Length; i++)
        {
            if (i < question.options.Count && answerTexts[i] != null)
            {
                answerTexts[i].text = question.options[i].text;
                answerTexts[i].gameObject.SetActive(true);
            }
            else if (answerTexts[i] != null)
            {
                answerTexts[i].gameObject.SetActive(false);
            }
            if (answerButtons[i] != null)
            {
                answerButtons[i].gameObject.SetActive(i < question.options.Count);
            }
        }
    }

    void ShowPancasilaChallenge(int tileNumber)
    {
        if (challengeData == null)
        {
            return;
        }

        PancasilaTile pancasila = challengeData.GetPancasilaTile(tileNumber);
        if (pancasila == null)
        {
            Debug.LogWarning("Pancasila data not found for tile " + tileNumber);
            return;
        }

        questionText.text = "Yang merupakan contoh penerapan \"" + pancasila.silaText + "\"";

        // Kumpulkan jawaban (1 benar + 3 salah)
        List<PancasilaAnswerOption> allAnswers = new List<PancasilaAnswerOption>();
        
        // Ambil 1 jawaban benar
        if (pancasila.correctAnswers.Count > 0)
        {
            string correctAnswer = pancasila.correctAnswers[UnityEngine.Random.Range(0, pancasila.correctAnswers.Count)];
            allAnswers.Add(new PancasilaAnswerOption { text = correctAnswer, isCorrect = true });
        }

        // Ambil 3 jawaban salah
        List<string> wrongAnswersCopy = new List<string>(pancasila.wrongAnswers);
        for (int i = 0; i < 3 && wrongAnswersCopy.Count > 0; i++)
        {
            int randomIndex = UnityEngine.Random.Range(0, wrongAnswersCopy.Count);
            allAnswers.Add(new PancasilaAnswerOption { text = wrongAnswersCopy[randomIndex], isCorrect = false });
            wrongAnswersCopy.RemoveAt(randomIndex);
        }

        // Acak jawaban
        ShuffleAnswers(allAnswers);
        
        // Find correct index after shuffle
        correctAnswerIndex = -1;
        for (int i = 0; i < allAnswers.Count; i++)
        {
            if (allAnswers[i].isCorrect)
            {
                correctAnswerIndex = i;
                break;
            }
        }

        // Display jawaban
        for (int i = 0; i < answerTexts.Length; i++)
        {
            if (i < allAnswers.Count && answerTexts[i] != null)
            {
                answerTexts[i].text = allAnswers[i].text;
                answerTexts[i].gameObject.SetActive(true);
            }
            else if (answerTexts[i] != null)
            {
                answerTexts[i].gameObject.SetActive(false);
            }
            if (answerButtons[i] != null)
            {
                answerButtons[i].gameObject.SetActive(i < allAnswers.Count);
            }
        }
    }

    void OnAnswerSelected(int index)
    {
        if (answerSelected)
        {
            return;
        }

        if (isGameOver)
        {
            if (index == 3)
            {
                ExitToPlayerOptions();
            }
            return;
        }

        if (isNkriChallenge)
        {
            if (index != 3)
            {
                return;
            }
            answerSelected = true;
            HandleNkriClose();
            return;
        }

        if (isMovementNotification)
        {
            if (index != 3)
            {
                return;
            }
            answerSelected = true;
            HandleMovementNotificationClose();
            return;
        }

        answerSelected = true;
        
        bool isCorrect = (index == correctAnswerIndex);

        if (isCorrect)
        {
            Debug.Log("Jawaban benar!");
            HandleCorrectAnswer();
        }
        else
        {
            Debug.Log("Jawaban salah!");
            HandleWrongAnswer();
        }

        // Play FlyOut animation
        if (panelKartuAnimator != null)
        {
            panelKartuAnimator.SetTrigger("FlyOut");
        }

        // Show panel after answer after FlyOut
        StartCoroutine(ShowAfterAnswerPanel(isCorrect));
    }

    void HandleCorrectAnswer()
    {
        if (currentPlayer != null)
        {
            // Update score (add 10 points)
            if (currentPlayer.TryGetComponent<PlayerScore>(out PlayerScore scoreComponent))
            {
                scoreComponent.AddScore(10);
            }
        }
    }

    void HandleWrongAnswer()
    {
        // Score tidak bertambah
    }

    IEnumerator ShowAfterAnswerPanel(bool isCorrect)
    {
        // Wait for FlyOut animation to complete (assuming it takes ~0.5 seconds)
        yield return new WaitForSeconds(1.5f);

        if (panelAfterAnswer != null)
        {
            panelAfterAnswer.SetActive(true);
        }

        // Update info text
        if (teksInfo != null)
        {
            if (isCorrect)
            {
                teksInfo.text = "Jawaban Benar!";
                if (currentPlayer != null && currentPlayer.TryGetComponent<PlayerScore>(out PlayerScore scoreComponent))
                {
                    teksInfo.text = "Jawaban Benar!\n+10 Poin";
                }
            }
            else
            {
                teksInfo.text = "Jawaban Salah";
            }
        }

        // Trigger animation
        if (panelAfterAnswerAnimator != null)
        {
            panelAfterAnswerAnimator.SetTrigger("FlyInAndOutHorizontal");
        }

        // Hide challenge panel after panel after answer animation completes
        yield return new WaitForSeconds(2.5f);
        HideChallenge();
        isChallengeActive = false;
        ChallengeCompleted?.Invoke(currentPlayer);
    }

    public void ShowMovementNotification(string message, bool isLadder, PlayerMovement player)
    {
        answerSelected = false;
        currentPlayer = player;
        isChallengeActive = true;
        isNkriChallenge = false;
        isMovementNotification = true;
        isGameOver = false;

        gameObject.SetActive(true);
        if (panelKartu != null)
        {
            panelKartu.SetActive(true);
        }
        if (panelAfterAnswer != null)
        {
            panelAfterAnswer.SetActive(false);
        }

        if (EventSystem.current != null)
        {
            previousSendNavigationEvents = EventSystem.current.sendNavigationEvents;
            EventSystem.current.sendNavigationEvents = false;
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (jenisKartuText != null)
        {
            jenisKartuText.text = isLadder ? "Apersepsi!" : "Refleksi!";
        }

        if (questionText != null)
        {
            questionText.text = message;
        }

        // Tampilkan hanya tombol tutup (index 3)
        for (int i = 0; i < answerTexts.Length; i++)
        {
            bool isClose = i == 3;
            if (answerTexts[i] != null)
            {
                answerTexts[i].text = isClose ? "Tutup" : string.Empty;
                answerTexts[i].gameObject.SetActive(isClose);
            }
            if (answerButtons[i] != null)
            {
                answerButtons[i].gameObject.SetActive(isClose);
            }
        }

        SetAnswerButtonsInteractable(false);

        if (panelKartuAnimator != null)
        {
            panelKartuAnimator.SetTrigger("FlyInZoom");
            StartCoroutine(EnableButtonsAfterAnimation());
        }
        else
        {
            SetAnswerButtonsInteractable(true);
        }
    }

    void HandleMovementNotificationClose()
    {
        isMovementNotification = false;
        if (panelKartuAnimator != null)
        {
            panelKartuAnimator.SetTrigger("FlyOut");
        }

        StartCoroutine(FinishMovementNotification());
    }

    IEnumerator FinishMovementNotification()
    {
        yield return new WaitForSeconds(1.5f);
        HideChallenge();
        isChallengeActive = false;
        ChallengeCompleted?.Invoke(currentPlayer);
    }

    void HandleNkriClose()
    {
        if (panelKartuAnimator != null)
        {
            panelKartuAnimator.SetTrigger("FlyOut");
        }

        StartCoroutine(FinishNkriChallenge());
    }

    IEnumerator FinishNkriChallenge()
    {
        yield return new WaitForSeconds(3f);
        HideChallenge();
        isChallengeActive = false;
        ChallengeCompleted?.Invoke(currentPlayer);
    }

    void HideChallenge()
    {
        if (panelKartu != null)
        {
            panelKartu.SetActive(false);
        }
        if (panelAfterAnswer != null)
        {
            panelAfterAnswer.SetActive(false);
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = previousSendNavigationEvents;
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    void ShuffleAnswers(List<PancasilaAnswerOption> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);
            PancasilaAnswerOption temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    void UpdateJenisKartuTitle(string tileTag)
    {
        if (jenisKartuText == null)
        {
            return;
        }

        if (tileTag == "kartu_nkri")
        {
            jenisKartuText.text = "Kartu NKRI";
        }
        else if (tileTag == "kartu_soal")
        {
            jenisKartuText.text = "Kartu Soal";
        }
        else if (tileTag == "pancasila")
        {
            jenisKartuText.text = "Kartu Pancasila";
        }
        else
        {
            jenisKartuText.text = string.Empty;
        }
    }

    public void ShowGameOver(string winnerName)
    {
        answerSelected = false;
        currentPlayer = null;
        isChallengeActive = true;
        isNkriChallenge = false;
        isGameOver = true;

        gameObject.SetActive(true);
        if (panelKartu != null)
        {
            panelKartu.SetActive(true);
        }
        if (panelAfterAnswer != null)
        {
            panelAfterAnswer.SetActive(false);
        }

        if (EventSystem.current != null)
        {
            previousSendNavigationEvents = EventSystem.current.sendNavigationEvents;
            EventSystem.current.sendNavigationEvents = false;
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (jenisKartuText != null)
        {
            jenisKartuText.text = string.Empty;
        }

        if (questionText != null)
        {
            questionText.text = winnerName + " Menang";
        }

        ConfigureGameOverButtons();

        // Trigger FlyInZoom animation immediately
        if (panelKartuAnimator != null)
        {
            panelKartuAnimator.SetTrigger("FlyInZoom");
            StartCoroutine(EnableButtonsAfterAnimation());
        }
        else
        {
            SetAnswerButtonsInteractable(true);
        }
    }

    void ConfigureGameOverButtons()
    {
        for (int i = 0; i < answerTexts.Length; i++)
        {
            bool isExitButton = i == 3;
            if (answerTexts[i] != null)
            {
                if (isExitButton)
                {
                    answerTexts[i].text = "Keluar";
                }
                answerTexts[i].gameObject.SetActive(isExitButton);
            }

            if (answerButtons[i] != null)
            {
                answerButtons[i].gameObject.SetActive(isExitButton);
            }
        }
    }

    void ExitToPlayerOptions()
    {
        SceneManager.LoadScene("ScenePilihPlayer");
    }
}
