using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Replaces Unity's legacy LensFlare (which only renders in the left eye under
/// Single Pass Instanced OpenXR) with a stereo-safe additive billboard flare.
/// </summary>
public class VRSunFlare : MonoBehaviour
{
    private static bool registered;
    private static Material baseMaterial;
    private static Mesh quadMesh;

    private Camera mainCam;
    private Material instanceMaterial;
    private float angularSize = 0.45f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        if (registered) return;
        registered = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        LensFlare[] flares = Object.FindObjectsOfType<LensFlare>();
        if (flares == null || flares.Length == 0) return;

        if (baseMaterial == null)
        {
            baseMaterial = Resources.Load<Material>("VRSunFlareMat");
            if (baseMaterial == null)
            {
                Shader s = Shader.Find("Custom/VRSunFlare");
                if (s != null) baseMaterial = new Material(s);
            }
        }
        if (baseMaterial == null) return;

        if (quadMesh == null)
        {
            quadMesh = CreateQuadMesh();
        }

        foreach (LensFlare lf in flares)
        {
            if (lf == null || !lf.enabled || lf.flare == null) continue;

            Color col = lf.color;
            col.a = 1f;
            float brightness = Mathf.Max(0.25f, lf.brightness);

            // Disable broken legacy single-eye LensFlare
            lf.enabled = false;

            GameObject go = new GameObject("VRSunFlare_" + lf.gameObject.name);
            go.transform.position = lf.transform.position;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = quadMesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = new Material(baseMaterial);
            mat.SetColor("_Color", col);
            mat.SetFloat("_Brightness", brightness);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            VRSunFlare comp = go.AddComponent<VRSunFlare>();
            comp.instanceMaterial = mat;
            comp.angularSize = 0.42f * Mathf.Clamp(brightness, 0.55f, 1.4f);
        }
    }

    private void LateUpdate()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Transform camT = mainCam.transform;
        Vector3 toFlare = transform.position - camT.position;
        float dist = toFlare.magnitude;
        if (dist < 0.01f) return;

        // Keep billboard facing camera with consistent angular size regardless of world distance
        transform.rotation = Quaternion.LookRotation(toFlare / dist, camT.up);
        float scale = dist * angularSize;
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void OnDestroy()
    {
        if (instanceMaterial != null)
        {
            Destroy(instanceMaterial);
        }
    }

    private static Mesh CreateQuadMesh()
    {
        Mesh m = new Mesh { name = "VRSunFlareQuad" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f)
        };
        m.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateBounds();
        return m;
    }
}
