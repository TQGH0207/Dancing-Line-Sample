using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class SceneStatisticsWindow : EditorWindow
{
    private string sceneName = "";
    private int totalObjects = 0;          // 包含 GameObject + Detail + Tree
    private int totalTriangles = 0;
    private bool hasStats = false;

    [MenuItem("Window/Scene Statistics")]
    public static void ShowWindow()
    {
        GetWindow<SceneStatisticsWindow>("Scene Statistics");
    }

    private void OnGUI()
    {
        // 简化的刷新按钮
        if (GUILayout.Button("Refresh", GUILayout.Height(30)))
        {
            CalculateStatistics();
        }

        EditorGUILayout.Space();

        if (!hasStats)
        {
            GUILayout.Label("Press 'Refresh' to calculate.", EditorStyles.centeredGreyMiniLabel);
            return;
        }

        // 只保留核心数据展示
        EditorGUILayout.LabelField($"Total Objects: {totalObjects}");
        EditorGUILayout.LabelField($"Total Triangles: {totalTriangles}");
    }

    private void CalculateStatistics()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded)
        {
            Debug.LogWarning("No scene loaded.");
            hasStats = false;
            return;
        }

        sceneName = scene.name;
        int gameObjectCount = 0;
        int detailCount = 0;
        int treeCount = 0;
        totalTriangles = 0;

        Dictionary<GameObject, int> prefabCache = new Dictionary<GameObject, int>();

        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (GameObject root in rootObjects)
        {
            ProcessGameObject(root, ref gameObjectCount, ref totalTriangles, prefabCache,
                ref detailCount, ref treeCount);
        }

        totalObjects = gameObjectCount + detailCount + treeCount;
        hasStats = true;

        // Console 输出详细分类（便于调试）
        Debug.Log($"=== Scene Statistics for '{sceneName}' ===\n" +
                  $"GameObjects: {gameObjectCount}\n" +
                  $"Details: {detailCount}\n" +
                  $"Trees: {treeCount}\n" +
                  $"Total Objects: {totalObjects}\n" +
                  $"Total Triangles: {totalTriangles}");
    }

    private void ProcessGameObject(GameObject go, ref int gameObjectCount, ref int triCount,
        Dictionary<GameObject, int> cache, ref int detailCount, ref int treeCount)
    {
        gameObjectCount++;

        triCount += GetMeshTriangleCount(go);

        Terrain terrain = go.GetComponent<Terrain>();
        if (terrain != null)
        {
            ProcessTerrain(terrain, ref triCount, cache, ref detailCount, ref treeCount);
        }

        Transform transform = go.transform;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            ProcessGameObject(child.gameObject, ref gameObjectCount, ref triCount, cache,
                ref detailCount, ref treeCount);
        }
    }

    private int GetMeshTriangleCount(GameObject go)
    {
        int count = 0;
        MeshFilter mf = go.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
            count += mf.sharedMesh.triangles.Length / 3;

        SkinnedMeshRenderer smr = go.GetComponent<SkinnedMeshRenderer>();
        if (smr != null && smr.sharedMesh != null)
            count += smr.sharedMesh.triangles.Length / 3;

        return count;
    }

    private void ProcessTerrain(Terrain terrain, ref int triCount,
        Dictionary<GameObject, int> cache, ref int detailCount, ref int treeCount)
    {
        TerrainData data = terrain.terrainData;
        if (data == null) return;

        // 地形网格
        int heightmapRes = data.heightmapResolution;
        triCount += (heightmapRes - 1) * (heightmapRes - 1) * 2;

        // Details
        DetailPrototype[] detailProtos = data.detailPrototypes;
        for (int layer = 0; layer < detailProtos.Length; layer++)
        {
            DetailPrototype proto = detailProtos[layer];
            if (proto == null) continue;

            int triPerInstance = GetDetailTriangleCount(proto, cache);
            int[,] detailMap = data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, layer);
            int instanceCount = 0;
            foreach (int val in detailMap) instanceCount += val;

            detailCount += instanceCount;
            triCount += instanceCount * triPerInstance;
        }

        // Trees
        TreePrototype[] treeProtos = data.treePrototypes;
        TreeInstance[] treeInstances = data.treeInstances;
        foreach (TreeInstance ti in treeInstances)
        {
            int protoIndex = ti.prototypeIndex;
            if (protoIndex < 0 || protoIndex >= treeProtos.Length) continue;
            TreePrototype tp = treeProtos[protoIndex];
            if (tp == null || tp.prefab == null) continue;

            int triPerTree = GetPrefabTriangleCount(tp.prefab, cache);
            treeCount++;
            triCount += triPerTree;
        }
    }

    private int GetDetailTriangleCount(DetailPrototype proto, Dictionary<GameObject, int> cache)
    {
        if (proto.prototype != null)
            return GetPrefabTriangleCount(proto.prototype, cache);
        else
        {
            // 纹理渲染：Billboard 2 个三角形，Grass 4 个
            return proto.renderMode == DetailRenderMode.GrassBillboard ? 2 : 4;
        }
    }

    private int GetPrefabTriangleCount(GameObject prefab, Dictionary<GameObject, int> cache)
    {
        if (prefab == null) return 0;
        if (cache.TryGetValue(prefab, out int cached)) return cached;

        int total = 0;
        ComputeMeshTriangles(prefab.transform, ref total);
        cache[prefab] = total;
        return total;
    }

    private void ComputeMeshTriangles(Transform trans, ref int total)
    {
        MeshFilter mf = trans.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
            total += mf.sharedMesh.triangles.Length / 3;

        SkinnedMeshRenderer smr = trans.GetComponent<SkinnedMeshRenderer>();
        if (smr != null && smr.sharedMesh != null)
            total += smr.sharedMesh.triangles.Length / 3;

        foreach (Transform child in trans)
            ComputeMeshTriangles(child, ref total);
    }
}