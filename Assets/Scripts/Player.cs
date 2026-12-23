using UnityEngine;
using System.Collections;

public class Player : MonoBehaviour {
	public float speed;
	public float padding;
	public GameObject playerLaserPrefab;
	public float projectileSpeed;
	public float projectileRepeatRate;
	public AudioClip projectileSound;
	public float health = 250f;
	public AudioClip deathSound;
    public GameObject explosionPrefab;
    public int playerMaxShots;
    public float min;
    public float max;
    public float deadzone;
    public float mousedeadzone;
    
    private bool button = false;
    private float horizontalInput = 0f;
    private Rigidbody rb;
    static public int count = 0;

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

    void OnDestroy()
    {
        count = Mathf.Max(0, count - 1);
    }

    void Start()
    {
        PlayerTracker.SetTrackingObject(gameObject);
        count++;
    }

    void FireProjectile()
    {
        if (LaserScript.count < playerMaxShots)
        {
            GameObject laser = Instantiate(playerLaserPrefab, transform.position, Quaternion.identity);
            laser.GetComponent<Rigidbody>().velocity = new Vector3(0f, projectileSpeed, 0);
            AudioSource.PlayClipAtPoint(projectileSound, laser.transform.position);
        }
    }

    void Update()
    {
        horizontalInput = XRInputHelper.GetHorizontal();
        bool fireHeld = XRInputHelper.GetFire();

        if (fireHeld && !button)
        {
            button = true;
            InvokeRepeating(nameof(FireProjectile), 0.0001f, projectileRepeatRate);
        }
        else if (!fireHeld && button)
        {
            button = false;
            CancelInvoke(nameof(FireProjectile));
        }
    }

    void FixedUpdate()
    {
        if (horizontalInput < -deadzone && transform.position.x > min)
        {
            rb.MovePosition(new Vector3(
                Mathf.Clamp(transform.position.x - speed * Time.fixedDeltaTime, min, max),
                transform.position.y,
                transform.position.z));
        }
        else if (horizontalInput > deadzone && transform.position.x < max)
        {
            rb.MovePosition(new Vector3(
                Mathf.Clamp(transform.position.x + speed * Time.fixedDeltaTime, min, max),
                transform.position.y,
                transform.position.z));
        }
    }
}
