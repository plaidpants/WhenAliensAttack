using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class StartGame : MonoBehaviour {
	
    void Start()
    {
        PlayerTracker.SetTrackingObject(gameObject);
    }

    void Update()
    {
        if (XRInputHelper.GetConfirmDown())
        {
            SceneManager.LoadScene(2);
        }
    }
}
