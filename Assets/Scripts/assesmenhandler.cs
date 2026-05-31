using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class assesmenhandler : MonoBehaviour
{
    [Header("Prompt Soal Source")]
    [SerializeField] private bool loadFromPromptSoalMarkdown = true;
    [SerializeField] private TextAsset promptSoalMarkdown;

    int soalno;
    public AudioClip klipbenar;
    public AudioClip klipsalah;
    AudioSource sfx;

    public Text pesan;
    public GameObject Selesai;
    public GameObject senang;
    public GameObject sedih;
    public GameObject spawnerskor;

    public GameObject kembali;
    public Text tulisanskor;
    public Text nilai;
    public int initskor;

    public Text teksSoal;
    public Text[] buttons;
    public Text[] kunci;

    [TextArea]
    public string[] soal;
    public string[] buttona;
    public string[] buttonb;
    public string[] buttonc;
    public string[] buttond;
    public string answerstag;
    private int[] correctAnswerIndices;

    
    public TMP_InputField inputNama;
    string namaSiswa;
    public List<string> jawabans = new List<string>();

    CountdownTimer ct;
    bool assessmentStarted;

    private void Start()
    {
        ct = FindObjectOfType<CountdownTimer>();
        sfx = this.gameObject.GetComponent<AudioSource>();

        if (ct != null)
        {
            ct.paused = true;
        }

        assessmentStarted = false;

        initskor = 0;
        nilai.text = initskor.ToString();
    }

    public void MulaiAssesmen()
    {
        if (assessmentStarted)
        {
            return;
        }

        TryLoadQuestionsFromPromptSoal();

        soalno = 0;
        initskor = 0;
        jawabans.Clear();
        nilai.text = initskor.ToString();

        if (Selesai != null)
        {
            Selesai.SetActive(false);
        }

        if (kembali != null)
        {
            kembali.SetActive(false);
        }

        if (senang != null)
        {
            senang.SetActive(false);
        }

        if (sedih != null)
        {
            sedih.SetActive(false);
        }

        gantisoal();

        if (ct != null)
        {
            ct.paused = false;
            ct.timeisup = false;
        }

        assessmentStarted = true;
    }

    public void diklik()//pilih jawaban
    {
        if (!assessmentStarted)
        {
            return;
        }

        answerstag = EventSystem.current.currentSelectedGameObject.tag;
        string yangdipilih = EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text;
        foreach (Text button in buttons)//button didisable biar gak bisa di klik setelah pilih jawaban
            button.transform.parent.GetComponent<Button>().enabled = false;
        if (answerstag == "benar") //kalau jawaban benar 
        {
            answerstag = "salah";
            if (soalno < soal.Length - 1)//jika belum soal terakhir hanya popup.
            {
                senang.SetActive(true);
                StartCoroutine(waittodisable(2.0f, senang));
            }
            
            jawabans.Add("(BENAR) - " + yangdipilih);
            animspawnerskor(10, "++");
            sfx.PlayOneShot(klipbenar);
        }
        else//kalau jawaban salah
        {
            if (soalno < soal.Length - 1)//selagi belum soal terakhir (hanya popup)
            {
                sedih.SetActive(true);
                StartCoroutine(waittodisable(2.0f, sedih));
            }
            jawabans.Add("(SALAH) - " + yangdipilih);
            sfx.PlayOneShot(klipsalah);
        }

        if (soalno < soal.Length - 1)//kalau belum soal terakhir ganti soal
        {
            soalno++;
            gantisoal();
        }
        else  //kalau soal terakhir (mau jawaban terakhir salah ataupun benar)
        {
            if (ct != null)
                ct.paused = true;

            assessmentStarted = false;

            PlayerData data = new PlayerData(namaSiswa, initskor, jawabans);
            StartCoroutine(SendData(data));

            tulisanskor.text = "Skor Anda = " + initskor.ToString();
            pesan.text = "Selesai";
            Selesai.SetActive(true);
            kembali.SetActive(true);
        }
    }

    public IEnumerator waittodisable(float waittime, GameObject selebrasi)
    {
        yield return new WaitForSeconds(waittime);
        selebrasi.SetActive(false);
        foreach (Text button in buttons)
            button.transform.parent.GetComponent<Button>().enabled = true;
    }

    private void gantisoal()
    {

        for (int x = 0 ; x < soal.Length; x++)
            if (soalno == x)
            {
                teksSoal.text = soal[x];
                buttons[0].text = buttona[x];
                buttons[1].text = buttonb[x];
                buttons[2].text = buttonc[x];
                buttons[3].text = buttond[x];
                foreach (Text button in buttons)
                    button.transform.parent.tag = "salah";
                if (correctAnswerIndices != null && x < correctAnswerIndices.Length)
                {
                    int correctIndex = Mathf.Clamp(correctAnswerIndices[x], 0, buttons.Length - 1);
                    buttons[correctIndex].transform.parent.tag = "benar";
                }
                else if (kunci != null && x < kunci.Length && kunci[x] != null)
                {
                    kunci[x].transform.parent.tag = "benar";
                }
            }
    }

    void TryLoadQuestionsFromPromptSoal()
    {
        if (!loadFromPromptSoalMarkdown || promptSoalMarkdown == null)
        {
            return;
        }

        if (!PromptSoalParser.TryParse(promptSoalMarkdown.text, out List<SoalQuestion> parsedSoal, out _))
        {
            Debug.LogWarning("assesmenhandler: gagal parse promptsoal markdown.");
            return;
        }

        if (parsedSoal == null || parsedSoal.Count == 0)
        {
            Debug.LogWarning("assesmenhandler: Kartu Soal tidak ditemukan di promptsoal markdown.");
            return;
        }

        ShuffleList(parsedSoal);
        int count = Mathf.Min(10, parsedSoal.Count);
        soal = new string[count];
        buttona = new string[count];
        buttonb = new string[count];
        buttonc = new string[count];
        buttond = new string[count];
        correctAnswerIndices = new int[count];

        for (int i = 0; i < count; i++)
        {
            SoalQuestion item = parsedSoal[i];
            soal[i] = item.question;
            buttona[i] = item.options.Count > 0 ? item.options[0].text : string.Empty;
            buttonb[i] = item.options.Count > 1 ? item.options[1].text : string.Empty;
            buttonc[i] = item.options.Count > 2 ? item.options[2].text : string.Empty;
            buttond[i] = item.options.Count > 3 ? item.options[3].text : string.Empty;
            correctAnswerIndices[i] = item.correctIndex;
        }
    }

    private void Update()
    {
        if (!assessmentStarted)
        {
            return;
        }

        if (ct.timeisup && !Selesai.activeInHierarchy)
        {
            foreach (Text button in buttons)
                button.transform.parent.GetComponent<Button>().enabled = false;
            ct.paused = true;
            assessmentStarted = false;
            Selesai.SetActive(true);
            kembali.SetActive(true);
            tulisanskor.text = "yahh..";
            pesan.text = "Waktu Habis!";
        }
    }

    void animspawnerskor(int addedscore, string teks)
    {
        initskor = initskor + addedscore;
        nilai.text = initskor.ToString();
        spawnerskor.GetComponent<Text>().text = teks;
        spawnerskor.GetComponent<Animation>().Play();
    }

    public void setNamaSiswa()
    {
        namaSiswa = inputNama.text;
        Debug.Log(namaSiswa);
    }

    IEnumerator SendData(PlayerData data)
    {
        string url = "https://script.google.com/macros/s/AKfycbybe1Kt90phNAg_m-Xd0mMhcYlZhB3ljXYJvIFweASJf9uiyDDaT7ukAQ3uB5sxOqg9rQ/exec";
        string json = JsonUtility.ToJson(data);
        Debug.Log("Sending: " + json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Debug.Log("Success: " + request.downloadHandler.text);
        }
        else
        {
            Debug.Log("Error: " + request.error);
        }
    }

    void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    [System.Serializable]
    public class PlayerData
    {
        public string name;
        public int score;
        public List<string> jawaban = new List<string>(20);

        public PlayerData(string name, int score, List<string> jawaban)
        {
            this.name = name;
            this.score = score;
            this.jawaban = jawaban;
        }
    }
}