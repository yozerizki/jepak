using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class scenemanager : MonoBehaviour
{
    AudioSource sfx;
    Animator awan;
    GameObject panelexit;
    private void Start()
    {
        awan = GameObject.FindGameObjectWithTag("awan").GetComponent<Animator>();
        awan.Play("awanout");
        sfx = this.gameObject.GetComponent<AudioSource>();
        panelexit = GameObject.FindGameObjectWithTag("panelexit");
        
        if (panelexit != null)
            panelexit.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyUp(KeyCode.Escape)) {
            exitpressed();
        }
    }
    public void gotokuis()
    {
        StartCoroutine(waitandchangescene("scenekuis"));
    }
    public void gotohome()
    {
        StartCoroutine(waitandchangescene("scenemulai"));
    }

    public void gotomenu()
    {
        StartCoroutine(waitandchangescene("scenemenu"));
    }

    public void gotopetunjuk()
    {
        StartCoroutine(waitandchangescene("scenePetunjuk"));
    }

 
    public void gotomateri()
    {
        StartCoroutine(waitandchangescene("scenemateri"));
    }
   
    public void gotogameopt() {
        StartCoroutine(waitandchangescene("ScenePilihPlayer"));
    }


    public void restartscene() {
        StartCoroutine(waitandchangescene(SceneManager.GetActiveScene().name));
    }


    public void exitpressed() {
        panelexit.SetActive(true);
    }

    public void cancelexitgame()
    {
        panelexit.SetActive(false);
    }

    public void exitgame()
    {
        //sfx.PlayOneShot(kliksound);
        Application.Quit();
    }

    public string getThissceneName() {
        string a = SceneManager.GetActiveScene().name;
        return a;
    }

    IEnumerator waitandchangescene(string namascene)
    {
        awan.Play("awanin");
        //Wait Until Sound has finished playing
        while (sfx.isPlaying)
        {
            yield return null;
        }
        while (AwanIsPlaying())
        {
            yield return null;
        }
        //Audio has finished playing, disable GameObject
        SceneManager.LoadScene(namascene);
    }
    bool AwanIsPlaying()
    {
        return awan.GetCurrentAnimatorStateInfo(0).length >
               awan.GetCurrentAnimatorStateInfo(0).normalizedTime;
    }

}
