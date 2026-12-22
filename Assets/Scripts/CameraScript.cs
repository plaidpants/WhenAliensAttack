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

    void Awake()
    {
        Time.timeScale = 1f;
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
        if (SceneManager.GetActiveScene().buildIndex > 1 && (Input.GetKeyDown(KeyCode.P) || Input.GetButtonDown("Jump")))
        {
            Time.timeScale = Time.timeScale == 0f ? 1f : 0f;
        }

        if (Input.GetKeyDown(KeyCode.F12) || Input.GetButtonDown("Fire3"))
        {
            RecenterXR();
        }

        if (Input.GetKeyDown(KeyCode.F1))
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

        if (Input.GetKeyDown(KeyCode.F2))
        {
            ScreenCapture.CaptureScreenshot("Screenshot " + SceneManager.GetActiveScene().buildIndex + " " + i++ + ".png");
            print("screenshot");
        }


        if (Input.GetKeyDown(KeyCode.F4))
        {
            ScreenCapture.CaptureScreenshot("Screenshot" + screenshot + SceneManager.GetActiveScene().name + ".png", 2);
            screenshot++;
        }

#if !UNITY_ANDROID && !UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q))
        {
            Application.Quit();
        }
#endif

    }
}
