using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

public class CameraScript : MonoBehaviour
{
    int i = 0;

    public float sensitivity;
    public int screenshot = 0;
    private readonly List<XRInputSubsystem> xrInputSubsystems = new List<XRInputSubsystem>();

    private bool pausedByUser = false;

    void Awake()
    {
        Time.timeScale = 1f;
    }

    void OnEnable()
    {
        Application.focusChanged += OnFocusChanged;
    }

    void OnDisable()
    {
        Application.focusChanged -= OnFocusChanged;
    }

    void OnFocusChanged(bool hasFocus)
    {
        if (SceneManager.GetActiveScene().buildIndex <= 1) return;
        Time.timeScale = (hasFocus && !pausedByUser) ? 1f : 0f;
    }

    private void RecenterXR()
    {
        xrInputSubsystems.Clear();
        SubsystemManager.GetSubsystems(xrInputSubsystems);
        foreach (XRInputSubsystem subsystem in xrInputSubsystems)
        {
            subsystem.TryRecenter();
        }
    }

    void Update()
    {
        if (SceneManager.GetActiveScene().buildIndex > 1 && XRInputHelper.GetPauseDown())
        {
            pausedByUser = !pausedByUser;
            Time.timeScale = pausedByUser ? 0f : 1f;
        }

        if (XRInputHelper.GetRecenterDown())
        {
            RecenterXR();
        }

        if (XRInputHelper.GetNextSceneKeyDown())
        {
            if (SceneManager.GetActiveScene().buildIndex < SceneManager.sceneCountInBuildSettings - 1)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        if (XRInputHelper.GetScreenshotKeyDown())
        {
            ScreenCapture.CaptureScreenshot("Screenshot " + SceneManager.GetActiveScene().buildIndex + " " + i++ + ".png");
            print("screenshot");
        }


        if (XRInputHelper.GetHiResScreenshotKeyDown())
        {
            ScreenCapture.CaptureScreenshot("Screenshot" + screenshot + SceneManager.GetActiveScene().name + ".png", 2);
            screenshot++;
        }

#if !UNITY_ANDROID && !UNITY_EDITOR
        if (XRInputHelper.GetQuitKeyDown())
        {
            Application.Quit();
        }
#endif

    }
}
