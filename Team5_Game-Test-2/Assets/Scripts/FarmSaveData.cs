
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores farm data in memory while moving between Scenes.
/// Does not need to be attached to a GameObject.
/// </summary>
public static class FarmSaveData
{
    // Soil state for each cell
    public enum SoilState
    {
        Empty,
        Tilled,
        Watered
    }

    [Serializable]
    public class TileData
    {
        public SoilState soilState = SoilState.Empty;

        // Crop information
        public CropData cropData;
        public bool hasCrop;

        // Growth
        public float growthElapsedSeconds;
        public int currentStage = 1;

        // Fertilizer / mutation / quality
        public int fertilizerApplicationCount;
        public bool mutationRolled;
        public CropQuality quality = CropQuality.Normal;

        // Crop health
        public float currentHealth;
        public bool isDying;

        // Damage over time
        public float dotDamagePerSecond;
        public float dotRemainingSeconds;
        public float dotTickTimer;
    }

    // Scene name -> cell position -> saved tile data
    private static readonly Dictionary<string, Dictionary<Vector3Int, TileData>>
        savedScenes = new Dictionary<string, Dictionary<Vector3Int, TileData>>();

    /// <summary>
    /// Clears stored data when a new Play session starts.
    /// Scene transitions do NOT clear this data.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnNewPlaySession()
    {
        savedScenes.Clear();
    }

    /// <summary>
    /// Gets or creates the saved data dictionary for a Scene.
    /// </summary>
    private static Dictionary<Vector3Int, TileData> GetSceneData(string sceneName)
    {
        if (!savedScenes.TryGetValue(sceneName, out var sceneData))
        {
            sceneData = new Dictionary<Vector3Int, TileData>();
            savedScenes.Add(sceneName, sceneData);
        }

        return sceneData;
    }

    /// <summary>
    /// Save data for one farm tile.
    /// </summary>
    public static void SaveTile(
        string sceneName,
        Vector3Int cellPosition,
        TileData data)
    {
        if (string.IsNullOrEmpty(sceneName) || data == null)
            return;

        GetSceneData(sceneName)[cellPosition] = data;
    }

    /// <summary>
    /// Retrieve data for one farm tile.
    /// </summary>
    public static bool TryGetTile(
        string sceneName,
        Vector3Int cellPosition,
        out TileData data)
    {
        data = null;

        if (string.IsNullOrEmpty(sceneName))
            return false;

        if (!savedScenes.TryGetValue(sceneName, out var sceneData))
            return false;

        return sceneData.TryGetValue(cellPosition, out data);
    }

    /// <summary>
    /// Remove saved data for one tile.
    /// </summary>
    public static void RemoveTile(
        string sceneName,
        Vector3Int cellPosition)
    {
        if (string.IsNullOrEmpty(sceneName))
            return;

        if (savedScenes.TryGetValue(sceneName, out var sceneData))
        {
            sceneData.Remove(cellPosition);
        }
    }

    /// <summary>
    /// Remove all saved data for a Scene.
    /// </summary>
    public static void ClearScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return;

        savedScenes.Remove(sceneName);
    }

    /// <summary>
    /// Remove all farm data.
    /// </summary>
    public static void ClearAll()
    {
        savedScenes.Clear();
    }

    /// <summary>
    /// Check whether any data has been saved for a Scene.
    /// </summary>
    public static bool HasSceneData(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName)
            && savedScenes.ContainsKey(sceneName)
            && savedScenes[sceneName].Count > 0;
    }
}
