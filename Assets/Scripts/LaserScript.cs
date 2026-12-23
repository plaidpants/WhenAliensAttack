using UnityEngine;
using System.Collections;


public class LaserScript : MonoBehaviour {

    public static int count = 0;
    public GameObject explosionPrefab;
    public AudioClip deathSound;

    void OnTriggerEnter(Collider collider)
    {
        if (gameObject.name.Contains("LaserPlayer") && collider.gameObject.name.Contains("LaserAlien"))
        {
            SoundHelper.PlayAt(deathSound, transform.position);
            Destroy(collider.gameObject);
            Destroy(gameObject);
            GameObject explosion = Instantiate(explosionPrefab, transform.position, Quaternion.identity) as GameObject;
        }
    }

    void Awake()
    {
        // Increment synchronously on Instantiate so count always matches OnDestroy
        count++;
    }

    void Start()
    {
        // Safety lifetime so a stray laser that misses a Destroyer trigger can never lock out firing
        Destroy(gameObject, 6f);
    }

    void OnDestroy()
    {
        count = Mathf.Max(0, count - 1);
    }
}
