using UnityEngine;
using System.Collections;
using UnityEngine.XR;

public class PlayerCircleScript : MonoBehaviour {
    public float speed;
    public GameObject playerLaserPrefab;
    public float projectileSpeed;
    public float projectileRepeatRate;
    public AudioClip projectileSound;
    public AudioClip deathSound;
    public GameObject explosionPrefab;
    public int playerMaxShots;
    public Vector3 center;
    public float radius;

    private float positionAngle = 0;
    private float horizontalInput = 0f;
    private bool button = false;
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

    void UpdatePositionFromAngle()
    {
        float x = Mathf.Sin(positionAngle) * radius;
        float z = Mathf.Cos(positionAngle) * radius;
        Vector3 pos = new Vector3(x, 0, z) + center;
        Quaternion rot = Quaternion.LookRotation(center - pos, Vector3.up) * Quaternion.Euler(-90, 0, 0);

        rb.MovePosition(pos);
        rb.MoveRotation(rot);
    }

    void Start()
    {
        count++;

        PlayerTracker.SetTrackingObject(gameObject);

        // start position where we are currently looking
        Quaternion quaternion = Quaternion.identity;
        InputDevice centerEye = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        if (centerEye.isValid)
        {
            centerEye.TryGetFeatureValue(CommonUsages.centerEyeRotation, out quaternion);
        }

        Vector3 euler = quaternion.eulerAngles;
        positionAngle = euler.y * Mathf.Deg2Rad + 0.01f;

        UpdatePositionFromAngle();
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
        horizontalInput = Input.GetAxis("Horizontal");

        if (Input.GetButton("Fire1") && !button)
        {
            button = true;
            InvokeRepeating(nameof(FireProjectile), 0.0001f, projectileRepeatRate);
        }
        else if (!Input.GetButton("Fire1") && button)
        {
            button = false;
            CancelInvoke(nameof(FireProjectile));
        }
    }

    void FixedUpdate()
    {
        if (horizontalInput < 0f)
        {
            positionAngle -= speed * Time.fixedDeltaTime;
            UpdatePositionFromAngle();
        }
        else if (horizontalInput > 0f)
        {
            positionAngle += speed * Time.fixedDeltaTime;
            UpdatePositionFromAngle();
        }
    }
}
