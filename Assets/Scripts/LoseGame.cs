using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class LoseGame : MonoBehaviour
{
    AudioSource loseAudio;

    void Start()
    {
        loseAudio = GetComponent<AudioSource>();
        PlayerTracker.SetTrackingObject(gameObject);
    }

    void Update()
    {
        if (XRInputHelper.GetConfirmDown() || !loseAudio.isPlaying)
        {
            SceneManager.LoadScene(0);
        }
    }
}
