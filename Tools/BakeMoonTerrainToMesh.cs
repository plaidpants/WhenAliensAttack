using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BakeMoonTerrainToMesh
{
    private const string TerrainDataPath = "Assets/Moon Landscape/Terrain/Moon Terrain_x0_y0.asset";
    private const string OutputMeshPath = "Assets/Models/MoonTerrainMesh.asset";
    private const string OutputTexturePath = "Assets/Materials/MoonTerrainAlbedo.png";
    private const string OutputDetailAlbedoPath = "Assets/Materials/MoonSandDetail.png";
    private const string OutputDetailNormalPath = "Assets/Materials/MoonSandDetailNRM.png";
    private const string OutputMaterialPath = "Assets/Materials/MoonTerrainStatic.mat";
    private const string OutputPrefabPath = "Assets/Prefabs/MoonTerrainStatic.prefab";

    // 200x200 vertices = 40,000 verts (fits in 16-bit index buffer, smooth horizon, 1 draw call on Quest)
    private const int GridResolution = 200;
    private const int BakedTextureSize = 2048;

    [MenuItem("Tools/Moon Terrain/1. Bake Terrain to Static Mesh")]
    public static void BakeTerrain()
    {
        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
        if (terrainData == null)
        {
            Debug.LogError($"[BakeMoonTerrainToMesh] Could not find TerrainData at '{TerrainDataPath}'.");
            return;
        }

        // 1. Update existing Mesh asset directly in place (preserving GUID), or create if new
        Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutputMeshPath);
        if (savedMesh == null)
        {
            savedMesh = new Mesh { name = "MoonTerrainMesh" };
            AssetDatabase.CreateAsset(savedMesh, OutputMeshPath);
        }
        PopulateMeshFromTerrainData(savedMesh, terrainData, GridResolution);
        EditorUtility.SetDirty(savedMesh);
        AssetDatabase.SaveAssets();

        // 2. Bake blended splatmap + terrain layer textures into a single albedo PNG
        BakeAlbedoTexture(terrainData, OutputTexturePath, BakedTextureSize);
        AssetDatabase.ImportAsset(OutputTexturePath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(OutputTexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.maxTextureSize = BakedTextureSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.compressionQuality = 50;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        Texture2D bakedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(OutputTexturePath);

        // 3. Copy the primary sand diffuse + normal textures into Assets/Materials/ for crisp close-up tiling
        Texture2D detailAlbedo = null;
        Texture2D detailNormal = null;
        Vector2 detailTiling = new Vector2(40f, 40f);

        if (terrainData.terrainLayers != null && terrainData.terrainLayers.Length > 0 && terrainData.terrainLayers[0] != null)
        {
            TerrainLayer baseLayer = terrainData.terrainLayers[0];
            if (baseLayer.tileSize.x > 0.01f && baseLayer.tileSize.y > 0.01f)
            {
                detailTiling = new Vector2(
                    terrainData.size.x / baseLayer.tileSize.x,
                    terrainData.size.z / baseLayer.tileSize.y
                );
            }

            if (baseLayer.diffuseTexture != null)
            {
                string srcPath = AssetDatabase.GetAssetPath(baseLayer.diffuseTexture);
                if (!string.IsNullOrEmpty(srcPath) && File.Exists(srcPath))
                {
                    File.Copy(srcPath, OutputDetailAlbedoPath, true);
                    AssetDatabase.ImportAsset(OutputDetailAlbedoPath, ImportAssetOptions.ForceUpdate);
                    TextureImporter detImp = AssetImporter.GetAtPath(OutputDetailAlbedoPath) as TextureImporter;
                    if (detImp != null)
                    {
                        detImp.maxTextureSize = 1024;
                        detImp.textureCompression = TextureImporterCompression.Compressed;
                        detImp.compressionQuality = 50;
                        detImp.wrapMode = TextureWrapMode.Repeat;
                        detImp.SaveAndReimport();
                    }
                    detailAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(OutputDetailAlbedoPath);
                }
            }

            if (baseLayer.normalMapTexture != null)
            {
                string srcPath = AssetDatabase.GetAssetPath(baseLayer.normalMapTexture);
                if (!string.IsNullOrEmpty(srcPath) && File.Exists(srcPath))
                {
                    File.Copy(srcPath, OutputDetailNormalPath, true);
                    AssetDatabase.ImportAsset(OutputDetailNormalPath, ImportAssetOptions.ForceUpdate);
                    TextureImporter nrmImp = AssetImporter.GetAtPath(OutputDetailNormalPath) as TextureImporter;
                    if (nrmImp != null)
                    {
                        nrmImp.textureType = TextureImporterType.NormalMap;
                        nrmImp.maxTextureSize = 1024;
                        nrmImp.textureCompression = TextureImporterCompression.Compressed;
                        nrmImp.compressionQuality = 50;
                        nrmImp.wrapMode = TextureWrapMode.Repeat;
                        nrmImp.SaveAndReimport();
                    }
                    detailNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(OutputDetailNormalPath);
                }
            }
        }

        // 4. Update or create single-pass Legacy Bumped Diffuse Material (independent UVs for macro albedo + tiled normal map)
        Shader shader = Shader.Find("Legacy Shaders/Bumped Diffuse") ?? Shader.Find("Mobile/Diffuse");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(OutputMaterialPath);
        if (mat == null)
        {
            mat = new Material(shader) { name = "MoonTerrainStatic" };
            AssetDatabase.CreateAsset(mat, OutputMaterialPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetTexture("_MainTex", bakedTex);
        mat.SetTextureScale("_MainTex", Vector2.one);
        mat.SetColor("_Color", Color.white);

        if (detailNormal != null)
        {
            mat.SetTexture("_BumpMap", detailNormal);
            mat.SetTextureScale("_BumpMap", detailTiling);
        }
        EditorUtility.SetDirty(mat);
        Material savedMat = mat;

        // 5. Update Prefab in place (preserving internal fileIDs & scene overrides) or create if new
        StaticEditorFlags staticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
        if (File.Exists(OutputPrefabPath))
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(OutputPrefabPath);
            GameObjectUtility.SetStaticEditorFlags(prefabRoot, staticFlags);
            MeshFilter mf = prefabRoot.GetComponent<MeshFilter>() ?? prefabRoot.AddComponent<MeshFilter>();
            mf.sharedMesh = savedMesh;
            MeshRenderer mr = prefabRoot.GetComponent<MeshRenderer>() ?? prefabRoot.AddComponent<MeshRenderer>();
            mr.sharedMaterial = savedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            MeshCollider mc = prefabRoot.GetComponent<MeshCollider>() ?? prefabRoot.AddComponent<MeshCollider>();
            mc.sharedMesh = savedMesh;

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, OutputPrefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
        else
        {
            GameObject tempGo = new GameObject("Moon Terrain");
            GameObjectUtility.SetStaticEditorFlags(tempGo, staticFlags);

            MeshFilter mf = tempGo.AddComponent<MeshFilter>();
            mf.sharedMesh = savedMesh;

            MeshRenderer mr = tempGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = savedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            MeshCollider mc = tempGo.AddComponent<MeshCollider>();
            mc.sharedMesh = savedMesh;

            PrefabUtility.SaveAsPrefabAsset(tempGo, OutputPrefabPath);
            Object.DestroyImmediate(tempGo);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[BakeMoonTerrainToMesh] Baked static moon terrain ({savedMesh.vertexCount} verts, {savedMesh.triangles.Length / 3} tris) to '{OutputPrefabPath}'.");
    }

    [MenuItem("Tools/Moon Terrain/2. Replace Terrain in All Scenes")]
    public static void ReplaceTerrainInScenes()
    {
        GameObject staticPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OutputPrefabPath);
        if (staticPrefab == null)
        {
            Debug.LogError($"[BakeMoonTerrainToMesh] Run '1. Bake Terrain to Static Mesh' first ('{OutputPrefabPath}' not found).");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string originalScenePath = SceneManager.GetActiveScene().path;
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        int replacedTotal = 0;

        foreach (string guid in sceneGuids)
        {
            string scenePath = AssetDatabase.GUIDToAssetPath(guid);
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Terrain[] terrains = Object.FindObjectsOfType<Terrain>(true);

            if (terrains.Length == 0) continue;

            foreach (Terrain t in terrains)
            {
                GameObject oldGo = t.gameObject;
                Transform parent = oldGo.transform.parent;
                Vector3 pos = oldGo.transform.localPosition;
                Quaternion rot = oldGo.transform.localRotation;
                Vector3 scale = oldGo.transform.localScale;
                int siblingIndex = oldGo.transform.GetSiblingIndex();

                GameObject newInstance = (GameObject)PrefabUtility.InstantiatePrefab(staticPrefab, scene);
                newInstance.name = oldGo.name;
                newInstance.transform.SetParent(parent, false);
                newInstance.transform.localPosition = pos;
                newInstance.transform.localRotation = rot;
                newInstance.transform.localScale = scale;
                newInstance.transform.SetSiblingIndex(siblingIndex);

                Object.DestroyImmediate(oldGo);
                replacedTotal++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BakeMoonTerrainToMesh] Replaced {terrains.Length} Terrain(s) in '{scenePath}'.");
        }

        if (!string.IsNullOrEmpty(originalScenePath))
        {
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        Debug.Log($"[BakeMoonTerrainToMesh] Done! Replaced {replacedTotal} Terrain instance(s) across Assets/Scenes.");
    }

    private static void PopulateMeshFromTerrainData(Mesh mesh, TerrainData td, int res)
    {
        Vector3 size = td.size;
        int vertCount = res * res;
        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        int[] triangles = new int[(res - 1) * (res - 1) * 6];

        for (int z = 0; z < res; z++)
        {
            float v = (float)z / (res - 1);
            for (int x = 0; x < res; x++)
            {
                float u = (float)x / (res - 1);
                int idx = z * res + x;
                float y = td.GetInterpolatedHeight(u, v);

                vertices[idx] = new Vector3(u * size.x, y, v * size.z);
                uvs[idx] = new Vector2(u, v);
                normals[idx] = td.GetInterpolatedNormal(u, v);
            }
        }

        int t = 0;
        for (int z = 0; z < res - 1; z++)
        {
            for (int x = 0; x < res - 1; x++)
            {
                int i00 = z * res + x;
                int i10 = i00 + 1;
                int i01 = i00 + res;
                int i11 = i10 + res;

                triangles[t++] = i00;
                triangles[t++] = i01;
                triangles[t++] = i10;

                triangles[t++] = i10;
                triangles[t++] = i01;
                triangles[t++] = i11;
            }
        }

        mesh.Clear();
        mesh.name = "MoonTerrainMesh";
        mesh.indexFormat = vertCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
    }

    private static void BakeAlbedoTexture(TerrainData td, string outputPath, int texSize)
    {
        TerrainLayer[] layers = td.terrainLayers;
        int alphaW = td.alphamapWidth;
        int alphaH = td.alphamapHeight;
        int layerCount = td.alphamapLayers;
        float[,,] alphamaps = layerCount > 0 ? td.GetAlphamaps(0, 0, alphaW, alphaH) : null;

        Texture2D[] readableLayerTextures = new Texture2D[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i] != null && layers[i].diffuseTexture != null)
            {
                readableLayerTextures[i] = MakeReadableCopy(layers[i].diffuseTexture, 256);
            }
        }

        Texture2D result = new Texture2D(texSize, texSize, TextureFormat.RGB24, false);
        Color[] pixels = new Color[texSize * texSize];
        Vector3 size = td.size;

        for (int py = 0; py < texSize; py++)
        {
            float v = (float)py / (texSize - 1);
            int ay = Mathf.Clamp(Mathf.RoundToInt(v * (alphaH - 1)), 0, alphaH - 1);

            for (int px = 0; px < texSize; px++)
            {
                float u = (float)px / (texSize - 1);
                int ax = Mathf.Clamp(Mathf.RoundToInt(u * (alphaW - 1)), 0, alphaW - 1);

                Color blended = Color.black;
                float weightSum = 0f;

                if (alphamaps != null)
                {
                    int count = Mathf.Min(layerCount, readableLayerTextures.Length);
                    for (int l = 0; l < count; l++)
                    {
                        float w = alphamaps[ay, ax, l];
                        if (w <= 0.001f || readableLayerTextures[l] == null) continue;

                        Vector2 tileSize = layers[l].tileSize;
                        float tileU = tileSize.x > 0.001f ? (u * size.x) / tileSize.x : u;
                        float tileV = tileSize.y > 0.001f ? (v * size.z) / tileSize.y : v;
                        Color sample = readableLayerTextures[l].GetPixelBilinear(tileU % 1f, tileV % 1f);
                        blended += sample * w;
                        weightSum += w;
                    }
                }

                if (weightSum < 0.001f)
                {
                    blended = new Color(0.55f, 0.55f, 0.55f, 1f);
                }
                else
                {
                    blended /= weightSum;
                    blended.a = 1f;
                }

                pixels[py * texSize + px] = blended;
            }
        }

        result.SetPixels(pixels);
        result.Apply();

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        File.WriteAllBytes(outputPath, result.EncodeToPNG());

        Object.DestroyImmediate(result);
        foreach (Texture2D tex in readableLayerTextures)
        {
            if (tex != null) Object.DestroyImmediate(tex);
        }
    }

    private static Texture2D MakeReadableCopy(Texture2D source, int size)
    {
        RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(source, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D copy = new Texture2D(size, size, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        copy.Apply();

        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return copy;
    }
}
