using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class EndGameScript : MonoBehaviour {

    void OnTriggerEnter(Collider collider)
    {
        if (collider.gameObject.CompareTag("Alien"))
        {
            SceneManager.LoadScene(1);
        }
    }
}
