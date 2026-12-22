using UnityEngine;
using System.Collections;

public class UFOControllerCircle : MonoBehaviour {
    public GameObject explosionPrefab;
    public AudioClip deathSound;
    public float speed;
    public float rotationSpeed;
    private float positionAngle;
    public static int count = 0;
    public float radius;
    public Vector3 center;
    public float MaxLoopDegrees;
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
    }

    void Start()
    {
        count++;

        // start it spinning
        rb.angularVelocity = Vector3.down * rotationSpeed;

        // start position 
        positionAngle = 0;

        float x = Mathf.Sin(positionAngle) * radius;
        float z = Mathf.Cos(positionAngle) * radius;
        Vector3 pos = new Vector3(x, 0, z) + center;

        rb.MovePosition(pos);
    }

    void FixedUpdate()
    {
        positionAngle += speed * Time.fixedDeltaTime;

        float x = Mathf.Sin(positionAngle) * radius;
        float z = Mathf.Cos(positionAngle) * radius;
        Vector3 pos = new Vector3(x, 0, z) + center;

        rb.MovePosition(pos);

        if (positionAngle > Mathf.Deg2Rad * MaxLoopDegrees)
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        count = Mathf.Max(0, count - 1);
    }
}
