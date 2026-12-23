using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
#endif

/// <summary>
/// OpenXR feature that queries XR_FB_display_refresh_rate on Meta Quest headsets
/// and automatically requests the highest supported display refresh rate (e.g. 90Hz / 120Hz).
/// </summary>
#if UNITY_EDITOR
[OpenXRFeature(
    UiName = "Quest Auto Max Refresh Rate",
    BuildTargetGroups = new[] { BuildTargetGroup.Android },
    Company = "MAMED",
    Desc = "Automatically requests the highest display refresh rate supported by the Meta Quest headset via XR_FB_display_refresh_rate.",
    OpenxrExtensionStrings = "XR_FB_display_refresh_rate",
    Version = "1.0.0",
    FeatureId = FeatureId
)]
#endif
public class QuestRefreshRateFeature : OpenXRFeature
{
    public const string FeatureId = "com.whenaliensattack.openxr.questrefreshrate";
    private const string ExtensionName = "XR_FB_display_refresh_rate";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetInstanceProcAddrDelegate(
        ulong instance,
        [MarshalAs(UnmanagedType.LPStr)] string name,
        out IntPtr function);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EnumerateDisplayRefreshRatesFBDelegate(
        ulong session,
        uint displayRefreshRateCapacityInput,
        out uint displayRefreshRateCountOutput,
        [Out] float[] displayRefreshRates);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int RequestDisplayRefreshRateFBDelegate(
        ulong session,
        float displayRefreshRate);

    private EnumerateDisplayRefreshRatesFBDelegate enumerateRefreshRates;
    private RequestDisplayRefreshRateFBDelegate requestRefreshRate;
    private bool extensionAvailable;

    protected override bool OnInstanceCreate(ulong xrInstance)
    {
        extensionAvailable = false;
        enumerateRefreshRates = null;
        requestRefreshRate = null;

        if (!OpenXRRuntime.IsExtensionEnabled(ExtensionName))
        {
            return true;
        }

        IntPtr procAddrPtr = xrGetInstanceProcAddr;
        if (procAddrPtr == IntPtr.Zero)
        {
            return true;
        }

        GetInstanceProcAddrDelegate getProcAddr =
            Marshal.GetDelegateForFunctionPointer<GetInstanceProcAddrDelegate>(procAddrPtr);

        if (getProcAddr(xrInstance, "xrEnumerateDisplayRefreshRatesFB", out IntPtr enumPtr) == 0 &&
            enumPtr != IntPtr.Zero &&
            getProcAddr(xrInstance, "xrRequestDisplayRefreshRateFB", out IntPtr reqPtr) == 0 &&
            reqPtr != IntPtr.Zero)
        {
            enumerateRefreshRates = Marshal.GetDelegateForFunctionPointer<EnumerateDisplayRefreshRatesFBDelegate>(enumPtr);
            requestRefreshRate = Marshal.GetDelegateForFunctionPointer<RequestDisplayRefreshRateFBDelegate>(reqPtr);
            extensionAvailable = true;
        }

        return true;
    }

    protected override void OnSessionBegin(ulong xrSession)
    {
        if (!extensionAvailable || enumerateRefreshRates == null || requestRefreshRate == null)
        {
            return;
        }

        if (enumerateRefreshRates(xrSession, 0, out uint count, null) != 0 || count == 0)
        {
            return;
        }

        float[] rates = new float[count];
        if (enumerateRefreshRates(xrSession, count, out count, rates) != 0)
        {
            return;
        }

        float maxRate = 0f;
        for (int i = 0; i < count; i++)
        {
            if (rates[i] > maxRate)
            {
                maxRate = rates[i];
            }
        }

        if (maxRate >= 60f)
        {
            int result = requestRefreshRate(xrSession, maxRate);
            if (result == 0)
            {
                Time.fixedDeltaTime = 1f / maxRate;
                Time.maximumDeltaTime = Time.fixedDeltaTime * 2f;
                Debug.Log($"[QuestRefreshRateFeature] Requested max display refresh rate: {maxRate} Hz");
            }
        }
    }
}
