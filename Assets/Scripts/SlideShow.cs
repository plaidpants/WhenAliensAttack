using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

public class SlideShow : MonoBehaviour {

    public float startNewLevelDelayTime;
    private float startNewLevelTime = 0;
    private readonly List<XRInputSubsystem> xrInputSubsystems = new List<XRInputSubsystem>();

    private void RecenterXR()
    {
        xrInputSubsystems.Clear();
        SubsystemManager.GetSubsystems(xrInputSubsystems);
        foreach (XRInputSubsystem subsystem in xrInputSubsystems)
        {
            subsystem.TryRecenter();
        }
    }
    
    void Start()
    {
        startNewLevelTime = Time.time;
    }

    void LoadNextScene()
    {
        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextIndex);
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    void Update()
    {
        if (Time.time > startNewLevelTime + startNewLevelDelayTime)
        {
            LoadNextScene();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F12))
        {
            RecenterXR();
        }

        if (Input.GetKeyDown(KeyCode.F1) || Input.GetButtonDown("Fire1") || Input.GetButtonDown("Submit"))
        {
            LoadNextScene();
        }
    }
}
