using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Stereo-safe Single-Pass-Instanced replacement for Unity's legacy LensFlare.
/// Uses the exact original Flare textures (spacesun.psd / clearsun.psd) and exact
/// 20/21-element definitions from Sun (from space).flare and Cold Clear Sun.flare,
/// rendering all elements in a single draw call visible identically in both eyes.
/// </summary>
public class VRSunFlare : MonoBehaviour
{
    private struct FlareElement
    {
        public int imageIndex;
        public float position;
        public float size;
        public Color color;
        public bool rotate;
        public bool zoom;
        public bool fade;

        public FlareElement(int img, float pos, float sz, float r, float g, float b, bool rot, bool zm = true, bool fd = true)
        {
            imageIndex = img;
            position = pos;
            size = sz;
            color = new Color(r, g, b, 1f);
            rotate = rot;
            zoom = zm;
            fade = fd;
        }
    }

    // Unity Flare TextureLayout = 0 ("1 Large 4 Small" on 256x512 vertical atlas)
    private static readonly Rect[] Layout1Large4Small =
    {
        new Rect(0.00f, 0.50f, 1.00f, 0.50f), // 0: Large 256x256 (top half)
        new Rect(0.00f, 0.25f, 0.50f, 0.25f), // 1: Small 128x128 (bottom half, top-left)
        new Rect(0.50f, 0.25f, 0.50f, 0.25f), // 2: Small 128x128 (bottom half, top-right)
        new Rect(0.00f, 0.00f, 0.50f, 0.25f), // 3: Small 128x128 (bottom half, bottom-left)
        new Rect(0.50f, 0.00f, 0.50f, 0.25f), // 4: Small 128x128 (bottom half, bottom-right)
    };

    // Exact elements from Assets/Lens Flares/Sun (from space).flare
    private static readonly FlareElement[] SpaceSunElements =
    {
        new FlareElement(0,  0.00f, 30f, 1.000f, 1.000f, 1.000f, false),
        new FlareElement(1,  0.00f, 50f, 1.000f, 1.000f, 1.000f, false),
        new FlareElement(2,  0.20f, 25f, 1.000f, 1.000f, 1.000f, true),
        new FlareElement(2,  0.20f,  5f, 1.000f, 1.000f, 1.000f, true),
        new FlareElement(2, -0.50f, 12f, 0.246f, 0.246f, 0.246f, true),
        new FlareElement(2,  0.30f, 12f, 1.000f, 1.000f, 1.000f, true),
        new FlareElement(3,  0.30f, 40f, 0.092f, 0.092f, 0.092f, true),
        new FlareElement(3,  2.00f, 60f, 0.077f, 0.077f, 0.077f, true),
        new FlareElement(4,  1.50f, 15f, 0.054f, 0.054f, 0.054f, true),
        new FlareElement(4,  1.00f, 30f, 0.015f, 0.015f, 0.015f, true),
        new FlareElement(4, -0.25f, 15f, 0.123f, 0.123f, 0.123f, true),
        new FlareElement(2,  1.00f,  5f, 0.323f, 0.323f, 0.323f, true),
        new FlareElement(2,  1.40f,  4f, 0.323f, 0.323f, 0.323f, true),
        new FlareElement(2,  1.30f,  5f, 0.323f, 0.323f, 0.323f, true),
        new FlareElement(2,  1.75f, 15f, 0.323f, 0.323f, 0.323f, true),
        new FlareElement(2,  2.00f,  2f, 0.323f, 0.323f, 0.323f, true),
        new FlareElement(2, -0.50f,  5f, 0.323f, 0.323f, 0.323f, true),
        new FlareElement(2,  1.65f,  8f, 0.108f, 0.108f, 0.108f, true),
        new FlareElement(2,  0.50f, 10f, 0.138f, 0.138f, 0.138f, true),
        new FlareElement(2,  0.40f,  3f, 0.323f, 0.323f, 0.323f, true),
    };

    // Exact elements from Assets/Lens Flares/Cold Clear Sun.flare
    private static readonly FlareElement[] ClearSunElements =
    {
        new FlareElement(0,  0.000f, 40f, 1.000f, 1.000f, 1.000f, true),
        new FlareElement(1,  0.000f, 20f, 0.354f, 0.354f, 0.354f, false),
        new FlareElement(1,  0.100f, 10f, 0.354f, 0.354f, 0.354f, false),
        new FlareElement(4,  0.100f,  5f, 0.138f, 0.121f, 0.100f, true),
        new FlareElement(4, -0.200f,  2f, 0.138f, 0.121f, 0.100f, true),
        new FlareElement(2, -0.100f, 15f, 0.269f, 0.269f, 0.269f, true),
        new FlareElement(2,  2.500f, 15f, 0.269f, 0.269f, 0.269f, true),
        new FlareElement(3,  0.250f, 50f, 0.177f, 0.177f, 0.177f, true),
        new FlareElement(4,  1.900f,  2f, 0.069f, 0.069f, 0.069f, true),
        new FlareElement(2,  0.200f, 50f, 0.331f, 0.331f, 0.331f, true),
        new FlareElement(4,  0.500f,  1f, 0.123f, 0.123f, 0.123f, true),
        new FlareElement(4,  0.500f,  1f, 0.123f, 0.123f, 0.123f, true),
        new FlareElement(4,  0.500f,  1f, 0.123f, 0.123f, 0.123f, true),
        new FlareElement(4,  0.250f,  2f, 0.123f, 0.123f, 0.123f, true),
        new FlareElement(4,  0.251f,  1f, 0.300f, 0.300f, 0.300f, true),
        new FlareElement(4,  2.000f,  3f, 0.108f, 0.050f, 0.050f, true),
        new FlareElement(4,  2.100f,  1f, 0.215f, 0.132f, 0.035f, true),
        new FlareElement(4,  2.150f,  3f, 0.110f, 0.131f, 0.022f, true),
        new FlareElement(4,  2.200f,  1f, 0.006f, 0.104f, 0.131f, true),
        new FlareElement(4,  2.300f,  2f, 0.021f, 0.041f, 0.169f, true),
        new FlareElement(3,  2.000f, 20f, 0.185f, 0.185f, 0.185f, true),
    };

    private static bool registered;

    private Vector3 sunDirection;
    private float brightness;
    private float fadeSpeed;
    private float currentVisibility;
    private FlareElement[] elements;

    private Camera mainCam;
    private Mesh mesh;
    private MeshRenderer meshRenderer;
    private Vector3[] vertices;
    private Color[] colors;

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

        Camera cam = Camera.main;
        Vector3 initialCamPos = cam != null ? cam.transform.position : Vector3.zero;

        foreach (LensFlare lf in flares)
        {
            if (lf == null || !lf.enabled || lf.flare == null) continue;

            bool isClearSun = lf.flare.name.Contains("Cold Clear");
            Material mat = Resources.Load<Material>(isClearSun ? "VRFlares_ClearSun" : "VRFlares_SpaceSun");
            if (mat == null) continue;

            Vector3 dir = lf.transform.position - initialCamPos;
            if (dir.sqrMagnitude < 0.0001f) continue;
            dir.Normalize();

            float bright = lf.brightness;
            float fadeSpd = lf.fadeSpeed > 0f ? lf.fadeSpeed : 3f;

            // Disable Unity's single-eye legacy LensFlare
            lf.enabled = false;

            GameObject go = new GameObject("VRSunFlare_" + lf.gameObject.name);
            VRSunFlare comp = go.AddComponent<VRSunFlare>();
            comp.Setup(dir, bright, fadeSpd, isClearSun ? ClearSunElements : SpaceSunElements, mat);
        }
    }

    private void Setup(Vector3 dir, float bright, float fadeSpd, FlareElement[] elems, Material mat)
    {
        sunDirection = dir;
        brightness = bright;
        fadeSpeed = fadeSpd;
        elements = elems;

        int count = elements.Length;
        vertices = new Vector3[count * 4];
        colors = new Color[count * 4];
        Vector2[] uvs = new Vector2[count * 4];
        int[] tris = new int[count * 6];

        for (int i = 0; i < count; i++)
        {
            Rect r = Layout1Large4Small[Mathf.Clamp(elements[i].imageIndex, 0, Layout1Large4Small.Length - 1)];
            int v = i * 4;
            uvs[v + 0] = new Vector2(r.xMin, r.yMin);
            uvs[v + 1] = new Vector2(r.xMax, r.yMin);
            uvs[v + 2] = new Vector2(r.xMin, r.yMax);
            uvs[v + 3] = new Vector2(r.xMax, r.yMax);

            int t = i * 6;
            tris[t + 0] = v + 0;
            tris[t + 1] = v + 2;
            tris[t + 2] = v + 1;
            tris[t + 3] = v + 2;
            tris[t + 4] = v + 3;
            tris[t + 5] = v + 1;
        }

        mesh = new Mesh { name = "VRSunFlareMesh" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = tris;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);

        MeshFilter mf = gameObject.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = mat;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    private void LateUpdate()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || elements == null) return;

        Transform camT = mainCam.transform;
        Vector3 camPos = camT.position;
        Vector3 sunDir = sunDirection;
        float dot = Vector3.Dot(sunDir, camT.forward);

        float targetVis = dot <= 0.1f ? 0f : 1f;
        currentVisibility = Mathf.MoveTowards(currentVisibility, targetVis, Time.unscaledDeltaTime * fadeSpeed);

        if (currentVisibility <= 0.001f || dot <= 0.1f)
        {
            meshRenderer.enabled = false;
            return;
        }

        meshRenderer.enabled = true;

        // Place all flare elements on a far plane perpendicular to camera forward (stereo-consistent in both eyes)
        float planeDist = Mathf.Min(150f, mainCam.farClipPlane * 0.5f);
        Vector3 planeCenter = camPos + camT.forward * planeDist;
        Vector3 sunOnPlane = camPos + sunDir * (planeDist / dot);

        Vector3 camRight = camT.right;
        Vector3 camUp = camT.up;

        // Distance from center in angular units (used for edge fade & zoom)
        Vector3 axisOffset = sunOnPlane - planeCenter;
        float radialAngle = axisOffset.magnitude / planeDist;
        float edgeFade = Mathf.Clamp01(1.35f - radialAngle * 0.85f);
        float zoomFactor = Mathf.Clamp(1.0f - radialAngle * 0.35f, 0.35f, 1.0f);
        float baseAngle = Mathf.Atan2(Vector3.Dot(axisOffset, camUp), Vector3.Dot(axisOffset, camRight));

        // Convert Unity's Flare m_Size (0..60) into world-plane size at planeDist
        float unitScale = planeDist * 0.016f * Mathf.Clamp(brightness, 0.2f, 2.0f);

        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;

        int count = elements.Length;
        for (int i = 0; i < count; i++)
        {
            FlareElement e = elements[i];

            // Unity Flare m_Position: 0 = on Sun, 1 = screen center, 2 = opposite side of screen
            Vector3 center = Vector3.LerpUnclamped(sunOnPlane, planeCenter, e.position);

            float halfSize = e.size * unitScale * (e.zoom ? zoomFactor : 1f) * 0.5f;
            Vector3 rightVec = camRight;
            Vector3 upVec = camUp;

            if (e.rotate)
            {
                float c = Mathf.Cos(baseAngle);
                float s = Mathf.Sin(baseAngle);
                rightVec = camRight * c + camUp * s;
                upVec = -camRight * s + camUp * c;
            }

            Vector3 rOff = rightVec * halfSize;
            Vector3 uOff = upVec * halfSize;

            int v = i * 4;
            vertices[v + 0] = center - rOff - uOff;
            vertices[v + 1] = center + rOff - uOff;
            vertices[v + 2] = center - rOff + uOff;
            vertices[v + 3] = center + rOff + uOff;

            float alpha = currentVisibility * brightness * (e.fade ? edgeFade : 1f);
            Color elemCol = e.color * alpha;
            elemCol.a = 1f;

            colors[v + 0] = elemCol;
            colors[v + 1] = elemCol;
            colors[v + 2] = elemCol;
            colors[v + 3] = elemCol;
        }

        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.bounds = new Bounds(planeCenter, Vector3.one * (planeDist * 4f));
    }

    private void OnDestroy()
    {
        if (mesh != null)
        {
            Destroy(mesh);
        }
    }
}
