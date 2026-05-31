using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SoundManager : MonoBehaviour
{

    public Sprite mute;
    public Sprite unmute;
    public Image soundicon;
    public AudioSource[] bgms;


    Button buttonmute;
    public void Awake()
    {

        mute = Resources.Load("mut", typeof(Sprite)) as Sprite;
        unmute = Resources.Load("unmut", typeof(Sprite)) as Sprite;
        soundicon = GameObject.Find("vol").GetComponent<Image>();
        buttonmute = GameObject.Find("vol").GetComponent<Button>();
        bgms = GameObject.Find("holder").GetComponents<AudioSource>();
        buttonmute.onClick.AddListener(mutepressed);

        // Terapkan state sound dari dontDestroy saat scene baru dimuat
        if (!dontDestroy.Instance.soundon)
        {
            soundicon.sprite = mute;
            foreach (AudioSource bgm in bgms)
                bgm.Pause();
        }
        else
        {
            soundicon.sprite = unmute;
            foreach (AudioSource bgm in bgms)
                bgm.Play();
        }
    }

    public void mutepressed()
    {
        if (GameObject.Find("holder").GetComponent<dontDestroy>().soundon == true)
        {
            GameObject.Find("holder").GetComponent<dontDestroy>().soundon = false;
            soundicon.sprite = mute;
            foreach (AudioSource bgm in bgms)
                bgm.Pause();
        }
        else
        {
            GameObject.Find("holder").GetComponent<dontDestroy>().soundon = true;
            soundicon.sprite = unmute;
            foreach (AudioSource bgm in bgms)
                bgm.Play();
        }
    }
}