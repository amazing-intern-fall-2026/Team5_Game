using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;

public class FarmTileController : MonoBehaviour
{
    [Header("Tilemaps")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap farmSoilTilemap;

    [Header("Soil states")]
    [SerializeField] private TileBase tilledTile;
    [SerializeField] private TileBase wateredTile;

    [Header("Farm plot (10 x 5 = 50 cells)")]
    [SerializeField] private bool restrictToFarmPlot = true;
    [SerializeField] private Vector3Int farmPlotOriginCell = new Vector3Int(-5, -4, 0);
    [Min(1)][SerializeField] private int farmPlotWidth = 10;
    [Min(1)][SerializeField] private int farmPlotHeight = 5;

    [Header("Crop visuals")]
    [SerializeField] private Transform cropParent;
    [SerializeField] private int cropSortingOrder = 3;
    [SerializeField] private float cropVisualScale = 0.1f;

    [Header("Harvest")]
    [SerializeField] private ItemStorageController itemStorageController;

    private readonly Dictionary<Vector3Int, CropPlant> plantedCrops = new Dictionary<Vector3Int, CropPlant>();
    private string saveSceneKey;
    private bool isRestoring;

    private void Awake()
    {
        saveSceneKey = gameObject.scene.name;
    }

    private void Start()
    {
        RestoreFarm();
    }

    private void OnDisable()
    {
        if (!isRestoring && groundTilemap != null && farmSoilTilemap != null)
            SaveFarm();
    }

    public bool TryGetGroundCell(Vector3 worldPosition, out Vector3Int cellPosition)
    {
        cellPosition = Vector3Int.zero;
        if (groundTilemap == null) return false;
        cellPosition = groundTilemap.WorldToCell(worldPosition);
        return groundTilemap.GetTile(cellPosition) != null;
    }

    public Vector3 GetCellCenterWorld(Vector3Int cellPosition) => groundTilemap.GetCellCenterWorld(cellPosition);
    public Vector3Int FarmPlotOriginCell => farmPlotOriginCell;
    public int FarmPlotWidth => Mathf.Max(1, farmPlotWidth);
    public int FarmPlotHeight => Mathf.Max(1, farmPlotHeight);

    public bool IsInsideFarmPlot(Vector3Int cellPosition)
    {
        if (!restrictToFarmPlot) return true;
        return cellPosition.x >= farmPlotOriginCell.x
            && cellPosition.x < farmPlotOriginCell.x + FarmPlotWidth
            && cellPosition.y >= farmPlotOriginCell.y
            && cellPosition.y < farmPlotOriginCell.y + FarmPlotHeight;
    }

    public bool TryGetAdjacentGroundCell(Vector3 originWorldPosition, Vector2 direction, out Vector3Int targetCell)
    {
        targetCell = Vector3Int.zero;
        if (groundTilemap == null) return false;
        Vector3Int originCell = groundTilemap.WorldToCell(originWorldPosition);
        targetCell = originCell + new Vector3Int(Mathf.RoundToInt(direction.x), Mathf.RoundToInt(direction.y), 0);
        return groundTilemap.GetTile(targetCell) != null;
    }

    public Vector3 GetCellSize() => groundTilemap.layoutGrid.cellSize;


    public bool HoeAtWorldPosition(Vector3 worldPosition)
    {
        if (!TryGetGroundCell(worldPosition, out Vector3Int cellPosition) || !IsInsideFarmPlot(cellPosition)) return false;
        if (farmSoilTilemap.GetTile(cellPosition) != null) return false;
        farmSoilTilemap.SetTile(cellPosition, tilledTile);
        SaveTile(cellPosition);
        return true;
    }

    public bool WaterAtWorldPosition(Vector3 worldPosition)
    {
        Vector3Int cellPosition = groundTilemap.WorldToCell(worldPosition);
        if (!IsInsideFarmPlot(cellPosition)) return false;
        TileBase currentSoil = farmSoilTilemap.GetTile(cellPosition);
        if (currentSoil != tilledTile) return false;
        farmSoilTilemap.SetTile(cellPosition, wateredTile);
        SaveTile(cellPosition);
        return true;
    }

    public bool TryPlantAtWorldPosition(Vector3 worldPosition, CropData cropData)
    {
        if (cropData == null) return false;
        if (SeasonManager.Instance != null && !cropData.IsAllowedInSeason(SeasonManager.Instance.CurrentSeason))
        {
            Debug.Log($"Không thể trồng {cropData.cropName}: không phù hợp với {SeasonManager.GetSeasonDisplayName(SeasonManager.Instance.CurrentSeason)}.");
            return false;
        }

        Vector3Int cellPosition = groundTilemap.WorldToCell(worldPosition);
        if (!IsInsideFarmPlot(cellPosition)) return false;
        if (farmSoilTilemap.GetTile(cellPosition) != wateredTile) return false;
        if (plantedCrops.ContainsKey(cellPosition)) return false;

        CropPlant cropPlant = CreateCropObject(cellPosition, cropData, null);
        if (cropPlant == null) return false;
        plantedCrops.Add(cellPosition, cropPlant);
        RegisterCropDeath(cellPosition, cropPlant);
        SaveTile(cellPosition);
        return true;
    }

    private CropPlant CreateCropObject(Vector3Int cellPosition, CropData data, FarmSaveData.TileData savedData)
    {
        GameObject cropObject = new GameObject(data.cropName);
        Transform parent = cropParent != null ? cropParent : transform;
        cropObject.transform.SetParent(parent);
        cropObject.transform.position = groundTilemap.GetCellCenterWorld(cellPosition);
        cropObject.transform.localScale = Vector3.one * cropVisualScale;
        CropPlant cropPlant = cropObject.AddComponent<CropPlant>();
        cropPlant.Initialize(data, cropSortingOrder);
        if (savedData != null) cropPlant.RestoreState(savedData);
        return cropPlant;
    }

    private void RegisterCropDeath(Vector3Int cellPosition, CropPlant cropPlant)
    {
        cropPlant.Died += destroyedCrop => HandleCropDestroyed(cellPosition, destroyedCrop);
    }

    public bool TryHarvestAtWorldPosition(Vector3 worldPosition)
    {
        Vector3Int cellPosition = groundTilemap.WorldToCell(worldPosition);
        if (!plantedCrops.TryGetValue(cellPosition, out CropPlant cropPlant)) return false;
        if (!cropPlant.TryHarvest(out ItemData harvestItem, out int harvestAmount, out CropQuality harvestQuality)) return false;
        if (itemStorageController == null)
        {
            Debug.LogWarning("Chưa gán Item Storage Controller.");
            return false;
        }
        if (!itemStorageController.TryAddItem(harvestItem, harvestAmount, harvestQuality)) return false;

        ResetWaterAfterHarvest(cellPosition);
        plantedCrops.Remove(cellPosition);
        Destroy(cropPlant.gameObject);
        SaveTile(cellPosition);
        Debug.Log($"Thu hoạch thành công {harvestAmount} {harvestItem.itemName} [{CropQualityUtility.GetDisplayName(harvestQuality)}]; đã ưu tiên xếp vào Hotbar rồi Inventory.");
        return true;
    }


    private void ResetWaterAfterHarvest(Vector3Int cellPosition)
    {
        if (farmSoilTilemap == null || tilledTile == null)
        {
            Debug.LogWarning("Không thể làm khô đất sau thu hoạch: thiếu Farm Soil Tilemap hoặc Tilled Tile.");
            return;
        }
        farmSoilTilemap.SetTile(cellPosition, tilledTile);
    }

    private void HandleCropDestroyed(Vector3Int cellPosition, CropPlant destroyedCrop)
    {
        if (plantedCrops.TryGetValue(cellPosition, out CropPlant current) && current == destroyedCrop)
            plantedCrops.Remove(cellPosition);
        ResetWaterAfterHarvest(cellPosition);
        SaveTile(cellPosition);
    }

    public FertilizerApplicationResult ApplyFertilizerAtWorldPosition(Vector3 worldPosition, ItemData fertilizerItem, out string cropName, out float reducedSeconds)
    {
        cropName = string.Empty;
        reducedSeconds = 0f;
        if (!TryGetGroundCell(worldPosition, out Vector3Int cellPosition)
            || !plantedCrops.TryGetValue(cellPosition, out CropPlant cropPlant)
            || cropPlant == null)
            return FertilizerApplicationResult.NoCrop;

        cropName = cropPlant.CropName;
        FertilizerApplicationResult result = cropPlant.TryApplyFertilizer(fertilizerItem, out reducedSeconds);
        if (result == FertilizerApplicationResult.Success) SaveTile(cellPosition);
        return result;
    }


    // Save the whole farm plot so empty, tilled, and watered cells are remembered too.
    public void SaveFarm()
    {
        if (groundTilemap == null || farmSoilTilemap == null || string.IsNullOrEmpty(saveSceneKey)) return;
        for (int x = 0; x < FarmPlotWidth; x++)
            for (int y = 0; y < FarmPlotHeight; y++)
            {
                Vector3Int cell = farmPlotOriginCell + new Vector3Int(x, y, 0);
                if (groundTilemap.GetTile(cell) == null) continue;
                SaveTile(cell);
            }
    }

    private void SaveTile(Vector3Int cellPosition)
    {
        if (isRestoring || string.IsNullOrEmpty(saveSceneKey)) return;
        TileBase soil = farmSoilTilemap.GetTile(cellPosition);
        FarmSaveData.TileData data = new FarmSaveData.TileData();
        if (soil == wateredTile) data.soilState = FarmSaveData.SoilState.Watered;
        else if (soil == tilledTile) data.soilState = FarmSaveData.SoilState.Tilled;
        else data.soilState = FarmSaveData.SoilState.Empty;

        if (plantedCrops.TryGetValue(cellPosition, out CropPlant crop) && crop != null)
        {
            data = crop.GetSaveData();
            data.soilState = soil == wateredTile
                ? FarmSaveData.SoilState.Watered
                : FarmSaveData.SoilState.Tilled;
        }
        FarmSaveData.SaveTile(saveSceneKey, cellPosition, data);
    }

    private void RestoreFarm()
    {
        if (groundTilemap == null || farmSoilTilemap == null || string.IsNullOrEmpty(saveSceneKey)) return;
        isRestoring = true;
        try
        {
            for (int x = 0; x < FarmPlotWidth; x++)
                for (int y = 0; y < FarmPlotHeight; y++)
                {
                    Vector3Int cell = farmPlotOriginCell + new Vector3Int(x, y, 0);
                    if (groundTilemap.GetTile(cell) == null) continue;
                    if (!FarmSaveData.TryGetTile(saveSceneKey, cell, out FarmSaveData.TileData data) || data == null) continue;

                    switch (data.soilState)
                    {
                        case FarmSaveData.SoilState.Empty:
                            farmSoilTilemap.SetTile(cell, null);
                            break;
                        case FarmSaveData.SoilState.Tilled:
                            farmSoilTilemap.SetTile(cell, tilledTile);
                            break;
                        case FarmSaveData.SoilState.Watered:
                            farmSoilTilemap.SetTile(cell, wateredTile);
                            break;
                    }

                    if (data.hasCrop && data.cropData != null && !plantedCrops.ContainsKey(cell))
                    {
                        CropPlant cropPlant = CreateCropObject(cell, data.cropData, data);
                        plantedCrops.Add(cell, cropPlant);
                        RegisterCropDeath(cell, cropPlant);
                    }
                }
        }
        finally
        {
            isRestoring = false;
        }
    }
}
