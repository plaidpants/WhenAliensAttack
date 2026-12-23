using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

/// <summary>
/// Unified input helper supporting Unity's New Input System (required for Meta Quest OpenXR),
/// native OpenXR HMD head tracking & Touch controllers, plus keyboard/mouse/gamepad.
/// </summary>
public static class XRInputHelper
{
    private static int lastPollFrame = -1;

    private static bool prevFire;
    private static bool currFire;

    private static bool prevPause;
    private static bool currPause;

    private static bool prevRecenter;
    private static bool currRecenter;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
    private static bool prevGrip;
    private static bool currGrip;
#endif

    private static bool currMoveForward;
    private static float currHorizontal;
#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool hasValidXRController;
#endif

    private static readonly List<XRNodeState> nodeStates = new List<XRNodeState>();
    private static readonly List<XRInputSubsystem> inputSubsystems = new List<XRInputSubsystem>();
    private static readonly List<XRDisplaySubsystem> displaySubsystems = new List<XRDisplaySubsystem>();
    private static bool trackingOriginInitialized = false;

    public static void EnsureTrackingOriginInitialized()
    {
        if (trackingOriginInitialized || !XRSettings.isDeviceActive) return;

        inputSubsystems.Clear();
        SubsystemManager.GetSubsystems(inputSubsystems);
        foreach (XRInputSubsystem subsystem in inputSubsystems)
        {
            if (!subsystem.running) continue;

            if ((subsystem.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Device) != 0)
            {
                subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
            }
            subsystem.TryRecenter();
            trackingOriginInitialized = true;
        }

        // Enable medium Fixed Foveated Rendering and sync physics timestep to the headset refresh rate
        displaySubsystems.Clear();
        SubsystemManager.GetSubsystems(displaySubsystems);
        foreach (XRDisplaySubsystem display in displaySubsystems)
        {
            if (!display.running) continue;
            display.foveatedRenderingLevel = 0.5f;

            if (display.TryGetDisplayRefreshRate(out float refreshRate) && refreshRate >= 60f)
            {
                Time.fixedDeltaTime = 1f / refreshRate;
                Time.maximumDeltaTime = Time.fixedDeltaTime * 2f;
            }
        }
    }

    private static void PollIfNeeded()
    {
        if (lastPollFrame == Time.frameCount) return;
        lastPollFrame = Time.frameCount;

        prevFire = currFire;
        prevPause = currPause;
        prevRecenter = currRecenter;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        prevGrip = currGrip;
#endif

        currFire = false;
        currPause = false;
        currRecenter = false;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        currGrip = false;
#endif
        currMoveForward = false;
        currHorizontal = 0f;
#if UNITY_ANDROID && !UNITY_EDITOR
        hasValidXRController = false;
#endif

        if (!XRSettings.isDeviceActive || !Application.isFocused) return;

        UnityEngine.XR.InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        UnityEngine.XR.InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        PollHand(leftHand);
        PollHand(rightHand);
    }

    private static void PollHand(UnityEngine.XR.InputDevice hand)
    {
        if (!hand.isValid) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        hasValidXRController = true;
#endif

        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 stick))
        {
            if (Mathf.Abs(stick.x) > Mathf.Abs(currHorizontal))
            {
                currHorizontal = stick.x;
            }
        }

        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float triggerValue) && triggerValue > 0.5f)
        {
            currFire = true;
        }
        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary) && primary)
        {
            currFire = true;
        }
        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool secondary) && secondary)
        {
            currMoveForward = true;
        }
        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out bool menu) && menu)
        {
            currPause = true;
        }
        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool stickClick) && stickClick)
        {
            currRecenter = true;
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        if (hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float gripValue) && gripValue > 0.5f)
        {
            currGrip = true;
        }
#endif
    }

    private static bool UseNonXRInput()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return !hasValidXRController;
#else
        return true;
#endif
    }

    public static bool TryGetHeadPose(out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

#if ENABLE_INPUT_SYSTEM
        XRHMD hmd = InputSystem.GetDevice<XRHMD>();
        if (hmd != null)
        {
            position = hmd.centerEyePosition.ReadValue();
            rotation = hmd.centerEyeRotation.ReadValue();
            if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f)
            {
                rotation = hmd.deviceRotation.ReadValue();
            }
            if (position == Vector3.zero)
            {
                position = hmd.devicePosition.ReadValue();
            }
            if (rotation.x != 0f || rotation.y != 0f || rotation.z != 0f || rotation.w != 0f)
            {
                return true;
            }
        }
#endif

        bool gotPos = false;
        bool gotRot = false;

        nodeStates.Clear();
        InputTracking.GetNodeStates(nodeStates);
        for (int i = 0; i < nodeStates.Count; i++)
        {
            XRNodeState state = nodeStates[i];
            if (state.nodeType == XRNode.CenterEye || state.nodeType == XRNode.Head)
            {
                if (!gotPos && state.TryGetPosition(out Vector3 p))
                {
                    position = p;
                    gotPos = true;
                }
                if (!gotRot && state.TryGetRotation(out Quaternion r))
                {
                    rotation = r;
                    gotRot = true;
                }
                if (state.nodeType == XRNode.CenterEye && gotPos && gotRot)
                {
                    return true;
                }
            }
        }

        if (gotPos || gotRot) return true;

        UnityEngine.XR.InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (head.isValid)
        {
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 p))
            {
                position = p;
                gotPos = true;
            }
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion r))
            {
                rotation = r;
                gotRot = true;
            }
        }

        return gotPos || gotRot;
    }

    public static float GetHorizontal()
    {
        PollIfNeeded();
        if (!UseNonXRInput()) return currHorizontal;

        float other = 0f;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) other -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) other += 1f;
        }
        Gamepad gp = Gamepad.current;
        if (gp != null)
        {
            float gpX = gp.leftStick.x.ReadValue();
            if (Mathf.Abs(gpX) > Mathf.Abs(other)) other = gpX;
            float dpadX = gp.dpad.x.ReadValue();
            if (Mathf.Abs(dpadX) > Mathf.Abs(other)) other = dpadX;
        }
#else
        other = Input.GetAxis("Horizontal");
#endif
        return Mathf.Abs(currHorizontal) > Mathf.Abs(other) ? currHorizontal : other;
    }

    public static bool GetFire()
    {
        PollIfNeeded();
        if (!UseNonXRInput()) return currFire;
        if (currFire) return true;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.leftCtrlKey.isPressed) return true;
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed) return true;
        Gamepad gp = Gamepad.current;
        if (gp != null && (gp.buttonSouth.isPressed || gp.rightTrigger.ReadValue() > 0.5f)) return true;
        return false;
#else
        return Input.GetButton("Fire1");
#endif
    }

    public static bool GetConfirmDown()
    {
        PollIfNeeded();
        if (!UseNonXRInput()) return currFire && !prevFire;
        if (currFire && !prevFire) return true;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.leftCtrlKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) return true;
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
        Gamepad gp = Gamepad.current;
        if (gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame)) return true;
        return false;
#else
        return Input.GetButtonDown("Fire1") || Input.GetButtonDown("Submit");
#endif
    }

    public static bool GetMoveForward()
    {
        PollIfNeeded();
        if (!UseNonXRInput()) return currMoveForward;
        if (currMoveForward) return true;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.wKey.isPressed || kb.leftAltKey.isPressed)) return true;
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed) return true;
        Gamepad gp = Gamepad.current;
        if (gp != null && gp.buttonEast.isPressed) return true;
        return false;
#else
        return Input.GetKey(KeyCode.W) || Input.GetButton("Fire2");
#endif
    }

    public static bool GetMoveBackward()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && kb.sKey.isPressed;
#else
        return Input.GetKey(KeyCode.S);
#endif
    }

    public static Vector2 GetMouseDelta()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        return mouse != null ? mouse.delta.ReadValue() * 0.1f : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
    }

    public static bool GetPauseDown()
    {
        PollIfNeeded();
        if (!UseNonXRInput()) return currPause && !prevPause;
        if (currPause && !prevPause) return true;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.pKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) return true;
        Gamepad gp = Gamepad.current;
        if (gp != null && gp.startButton.wasPressedThisFrame) return true;
        return false;
#else
        return Input.GetKeyDown(KeyCode.P) || Input.GetButtonDown("Jump");
#endif
    }

    public static bool GetRecenterDown()
    {
        PollIfNeeded();
        if (!UseNonXRInput()) return currRecenter && !prevRecenter;
        if (currRecenter && !prevRecenter) return true;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.f12Key.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame)) return true;
        Gamepad gp = Gamepad.current;
        if (gp != null && gp.buttonWest.wasPressedThisFrame) return true;
        return false;
#else
        return Input.GetKeyDown(KeyCode.F12) || Input.GetButtonDown("Fire3");
#endif
    }

    public static bool GetNextSceneKeyDown()
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        PollIfNeeded();
        if (currGrip && !prevGrip) return true;
#endif
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && kb.f1Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F1);
#endif
    }

    public static bool GetScreenshotKeyDown()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && kb.f2Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F2);
#endif
    }

    public static bool GetHiResScreenshotKeyDown()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && kb.f4Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F4);
#endif
    }

    public static bool GetQuitKeyDown()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q);
#endif
    }
}
