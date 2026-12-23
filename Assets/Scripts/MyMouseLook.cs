using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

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

#if !UNITY_ANDROID || UNITY_EDITOR
    float rotationX = 0F;
    float rotationY = 0F;
#endif

    Quaternion originalRotation;
    Transform cameraTransform;

    void Awake()
    {
        Camera childCam = GetComponentInChildren<Camera>();
        cameraTransform = childCam != null ? childCam.transform : transform;
        originalRotation = transform.localRotation;

#if ENABLE_INPUT_SYSTEM
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

        if (childCam != null && childCam.GetComponent<TrackedPoseDriver>() == null)
        {
            TrackedPoseDriver tpd = childCam.gameObject.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.positionInput = new InputActionProperty(
                new InputAction("HMD Position", InputActionType.Value, "<XRHMD>/centerEyePosition"));
            tpd.rotationInput = new InputActionProperty(
                new InputAction("HMD Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation"));
            tpd.trackingStateInput = new InputActionProperty(
                new InputAction("HMD Tracking State", InputActionType.Value, "<XRHMD>/trackingState"));
        }
#endif
    }

    void Start()
    {
        Cursor.visible = false;
        XRInputHelper.EnsureTrackingOriginInitialized();
    }

    void Update()
    {
        if (!XRSettings.isDeviceActive)
        {
#if !UNITY_ANDROID || UNITY_EDITOR
            Vector2 mouseDelta = XRInputHelper.GetMouseDelta();
            rotationX += mouseDelta.x * sensitivityX;
            rotationY += mouseDelta.y * sensitivityY;

            rotationX = ClampAngle(rotationX, minimumX, maximumX);
            rotationY = ClampAngle(rotationY, minimumY, maximumY);

            Quaternion xQuaternion = Quaternion.AngleAxis(rotationX, Vector3.up);
            Quaternion yQuaternion = Quaternion.AngleAxis(rotationY, -Vector3.right);

            transform.localRotation = originalRotation * xQuaternion * yQuaternion;
#endif
        }

        if (XRInputHelper.GetMoveForward())
        {
            transform.position += cameraTransform.forward * sensitivity * Time.deltaTime;
        }
        if (XRInputHelper.GetMoveBackward())
        {
            transform.position -= cameraTransform.forward * sensitivity * Time.deltaTime;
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
