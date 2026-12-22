using UnityEngine;
using UnityEngine.XR;

[AddComponentMenu("Camera-Control/Mouse Look")]
public class MyMouseLook : MonoBehaviour
{
    public float sensitivityX = 15F;
    public float sensitivityY = 15F;
    public float sensitivity = 0.1f;

    public float minimumX = -360F;
    public float maximumX = 360F;

    public float minimumY = -60F;
    public float maximumY = 60F;

    float rotationX = 0F;
    float rotationY = 0F;

    Vector3 basePosition;
    Quaternion originalRotation;
    Transform cameraTransform;

    void Awake()
    {
        cameraTransform = transform;
        basePosition = transform.localPosition;
        originalRotation = transform.localRotation;
    }

    void OnEnable()
    {
        Application.onBeforeRender += OnBeforeRender;
    }

    void OnDisable()
    {
        Application.onBeforeRender -= OnBeforeRender;
    }

    void Start()
    {
        Cursor.visible = false;
    }

    void Update()
    {
        if (XRSettings.isDeviceActive)
        {
            UpdateXRPose();
        }
        else
        {
#if !UNITY_ANDROID || UNITY_EDITOR
            rotationX += Input.GetAxis("Mouse X") * sensitivityX;
            rotationY += Input.GetAxis("Mouse Y") * sensitivityY;

            rotationX = ClampAngle(rotationX, minimumX, maximumX);
            rotationY = ClampAngle(rotationY, minimumY, maximumY);

            Quaternion xQuaternion = Quaternion.AngleAxis(rotationX, Vector3.up);
            Quaternion yQuaternion = Quaternion.AngleAxis(rotationY, -Vector3.right);

            transform.localRotation = originalRotation * xQuaternion * yQuaternion;
#endif
        }

        if (Input.GetKey(KeyCode.W) || Input.GetButton("Fire2"))
        {
            Vector3 delta = cameraTransform.forward * sensitivity * Time.deltaTime;
            basePosition += delta;
            if (!XRSettings.isDeviceActive)
            {
                transform.localPosition = basePosition;
            }
        }
        if (Input.GetKey(KeyCode.S))
        {
            Vector3 delta = cameraTransform.forward * sensitivity * Time.deltaTime;
            basePosition -= delta;
            if (!XRSettings.isDeviceActive)
            {
                transform.localPosition = basePosition;
            }
        }
    }

    void OnBeforeRender()
    {
        if (XRSettings.isDeviceActive)
        {
            UpdateXRPose();
        }
    }

    void UpdateXRPose()
    {
        InputDevice centerEye = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        if (!centerEye.isValid) return;

        if (centerEye.TryGetFeatureValue(CommonUsages.centerEyePosition, out Vector3 headPos))
        {
            transform.localPosition = basePosition + (originalRotation * headPos);
        }
        if (centerEye.TryGetFeatureValue(CommonUsages.centerEyeRotation, out Quaternion headRot))
        {
            transform.localRotation = originalRotation * headRot;
        }
    }

    public static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360F)
            angle += 360F;
        if (angle > 360F)
            angle -= 360F;
        return Mathf.Clamp(angle, min, max);
    }
}
