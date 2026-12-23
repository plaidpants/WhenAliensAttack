using UnityEngine;

public class MoonScript : MonoBehaviour
{
    public float rotationSpeed;
    private Mesh generatedMesh;

    void Awake()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf != null)
        {
            generatedMesh = CreateSmoothSphere(0.5f, 64, 32);
            mf.sharedMesh = generatedMesh;
        }
    }

    void Start()
    {
        // start the moon rotating
        GetComponent<Rigidbody>().angularVelocity = Vector3.left * rotationSpeed;
    }

    void OnDestroy()
    {
        if (generatedMesh != null)
        {
            Destroy(generatedMesh);
        }
    }

    private static Mesh CreateSmoothSphere(float radius, int lonSegments, int latSegments)
    {
        int vertCount = (lonSegments + 1) * (latSegments + 1);
        Vector3[] vertices = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[lonSegments * latSegments * 6];

        int v = 0;
        for (int lat = 0; lat <= latSegments; lat++)
        {
            float vCoord = (float)lat / latSegments;
            float theta = vCoord * Mathf.PI;
            float sinTheta = Mathf.Sin(theta);
            float cosTheta = Mathf.Cos(theta);

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float uCoord = (float)lon / lonSegments;
                float phi = uCoord * Mathf.PI * 2f;
                Vector3 dir = new Vector3(
                    sinTheta * Mathf.Cos(phi),
                    cosTheta,
                    sinTheta * Mathf.Sin(phi));

                normals[v] = dir;
                vertices[v] = dir * radius;
                uvs[v] = new Vector2(uCoord, 1f - vCoord);
                v++;
            }
        }

        int t = 0;
        int stride = lonSegments + 1;
        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int i00 = lat * stride + lon;
                int i10 = i00 + 1;
                int i01 = i00 + stride;
                int i11 = i01 + 1;

                triangles[t++] = i00;
                triangles[t++] = i10;
                triangles[t++] = i01;

                triangles[t++] = i10;
                triangles[t++] = i11;
                triangles[t++] = i01;
            }
        }

        Mesh mesh = new Mesh { name = "SmoothPlanetSphere" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }
}
