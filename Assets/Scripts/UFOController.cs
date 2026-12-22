using UnityEngine;
using System.Collections;

public class UFOController : MonoBehaviour {
    
    public GameObject explosionPrefab;
    public AudioClip deathSound;
    public float speed;
    public float rotationSpeed;
    public float min;
    public float max;
    public static int count = 0;
    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnTriggerEnter(Collider collider)
    {
        if (!collider.gameObject.CompareTag("Untagged"))
        {
            AudioSource.PlayClipAtPoint(deathSound, transform.position);
            Destroy(collider.gameObject);
            Destroy(gameObject);
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        if ((transform.position.x > max) || (transform.position.x < min))
        {
            if (transform.parent != null)
            {
                Destroy(transform.parent.gameObject);
            }
            Destroy(gameObject);
        }
    }

    void Start()
    {
        count++;
        rb.velocity = Vector3.right * speed;
        rb.angularVelocity = Vector3.down * rotationSpeed;
    }

    void FixedUpdate()
    {
        if ((transform.position.x > max) || (transform.position.x < min))
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        count = Mathf.Max(0, count - 1);
    }
}
