using UnityEngine;
using System.Collections;

public class AlienController : MonoBehaviour {
    
	public GameObject enemyLaserPrefab;
	public GameObject explosionPrefab;
	public float projectileSpeed;
	public float shotsPerSeconds;
    public AudioClip deathSound;
    FormationScript formationScript;
    public GameObject formation;
    private bool freetofire;

    void OnTriggerEnter(Collider collider)
    {
        if (!collider.gameObject.CompareTag("Untagged"))
        {
            AudioSource.PlayClipAtPoint(deathSound, transform.position);
            Destroy(collider.gameObject);

            if (!collider.gameObject.CompareTag("Barrier"))
            {
                Destroy(gameObject);
                Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                if (formationScript != null)
                {
                    formationScript.alienFormationMeshUpdateTrigger1 = true;
                    formationScript.alienFormationMeshUpdateTrigger2 = true;
                }
            }
        }
    }

    void OnDestroy()
    {
        if (formationScript)
        {
            formationScript.SpeedUp();
        }
    }
    
    void Start()
    {
        formationScript = GetComponentInParent<FormationScript>();
        freetofire = false;
    }

    void FireProjectile()
    {
        if (!freetofire)
        {
            if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit))
            {
                if (!hit.collider.gameObject.CompareTag("Alien"))
                {
                    freetofire = true;
                }
            }
        }
        
        if (freetofire)
        {
            GameObject laser = Instantiate(enemyLaserPrefab, transform.position, Quaternion.identity);
            laser.GetComponent<Rigidbody>().velocity = new Vector3(0f, -projectileSpeed, 0);
        }
    }

    void FixedUpdate ()
    {
		float probability = shotsPerSeconds * Time.fixedDeltaTime;
		if (Random.value < probability)
		{
			FireProjectile();
		}
	}
}
