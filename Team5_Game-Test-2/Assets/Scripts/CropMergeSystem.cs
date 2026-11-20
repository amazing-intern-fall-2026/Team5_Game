
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CropMergeSystem : MonoBehaviour, IDropHandler
{
    [Header("Inventory")]
    [SerializeField] private ItemStorageController itemStorage;

    [Header("Input Slot UI")]
    [SerializeField] private Image inputIcon;
    [SerializeField] private Image inputQualityBadge;
    [SerializeField] private TextMeshProUGUI inputNameText;
    [SerializeField] private TextMeshProUGUI inputAmountText;

    [Header("Amount Selection UI")]
    [SerializeField] private TextMeshProUGUI batchAmountText;

    [Header("Result Slot UI")]
    [SerializeField] private Image resultIcon;
    [SerializeField] private Image resultQualityBadge;
    [SerializeField] private TextMeshProUGUI resultNameText;
    [SerializeField] private TextMeshProUGUI resultAmountText;

    [Header("Status UI")]
    [SerializeField] private TextMeshProUGUI statusText;

    private ItemData selectedItem;
    private CropQuality selectedQuality = CropQuality.Normal;

    private int batchAmount = 1;

    private const int ITEMS_PER_MERGE = 4;

    private bool HasSelection => selectedItem != null;

    private CropQuality ResultQuality
    {
        get
        {
            if (selectedQuality == CropQuality.Normal)
                return CropQuality.PurpleStar;

            if (selectedQuality == CropQuality.PurpleStar)
                return CropQuality.GoldStar;

            return CropQuality.GoldStar;
        }
    }

    private void Awake()
    {
        if (itemStorage == null)
        {
            itemStorage =
                FindFirstObjectByType<ItemStorageController>();
        }

        RefreshUI();
    }

    // =========================================
    // DRAG ITEM FROM INVENTORY / HOTBAR
    // =========================================

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null)
            return;

        InventoryItemUI inventorySource =
            eventData.pointerDrag
            .GetComponentInParent<InventoryItemUI>();

        if (inventorySource != null)
        {
            if (!inventorySource.IsEmpty)
            {
                SelectItem(
                    inventorySource.ItemData,
                    inventorySource.Quality
                );
            }

            return;
        }

        HotbarSlotUI hotbarSource =
            eventData.pointerDrag
            .GetComponentInParent<HotbarSlotUI>();

        if (hotbarSource != null && !hotbarSource.IsEmpty)
        {
            SelectItem(
                hotbarSource.CurrentItem,
                hotbarSource.Quality
            );
        }
    }

    // =========================================
    // SELECT ITEM
    // =========================================

    public void SelectItem(ItemData item, CropQuality quality)
    {
        if (item == null)
            return;

        if (item.itemType != ItemType.Produce)
        {
            SetStatus("Chỉ có thể ghép nông sản!");
            return;
        }

        if (quality == CropQuality.GoldStar)
        {
            SetStatus("Nông sản Sao Vàng đã đạt cấp cao nhất!");
            return;
        }

        int available = itemStorage.CountItem(item, quality);

        if (available < ITEMS_PER_MERGE)
        {
            SetStatus("Cần ít nhất 4 nông sản!");
            return;
        }

        selectedItem = item;
        selectedQuality = quality;

        batchAmount = 1;

        SetStatus("Đã chọn " + item.itemName);

        RefreshUI();
    }

    // =========================================
    // AMOUNT BUTTONS
    // =========================================

    public void IncreaseAmount()
    {
        if (!HasSelection)
            return;

        int available = itemStorage.CountItem(
            selectedItem,
            selectedQuality
        );

        int maxBatch = available / ITEMS_PER_MERGE;

        if (batchAmount < maxBatch)
        {
            batchAmount++;
            RefreshUI();
        }
    }

    public void DecreaseAmount()
    {
        if (!HasSelection)
            return;

        if (batchAmount > 1)
        {
            batchAmount--;
            RefreshUI();
        }
    }

    // =========================================
    // CLEAR SELECTION
    // =========================================

    public void ClearSelection()
    {
        selectedItem = null;
        selectedQuality = CropQuality.Normal;
        batchAmount = 1;

        SetStatus("Đã bỏ chọn nông sản.");

        RefreshUI();
    }

    // =========================================
    // MERGE
    // =========================================

    public void Merge()
    {
        if (!HasSelection || itemStorage == null)
        {
            SetStatus("Vui lòng chọn nông sản!");
            return;
        }

        int requiredAmount =
            batchAmount * ITEMS_PER_MERGE;

        int available = itemStorage.CountItem(
            selectedItem,
            selectedQuality
        );

        if (available < requiredAmount)
        {
            SetStatus("Không đủ nguyên liệu!");
            RefreshUI();
            return;
        }

        CropQuality outputQuality = ResultQuality;

        // Remove ingredients first.
        bool removed = itemStorage.TryRemoveItem(
            selectedItem,
            selectedQuality,
            requiredAmount
        );

        if (!removed)
        {
            SetStatus("Không thể lấy nguyên liệu!");
            return;
        }

        // Add upgraded crops to Inventory / Hotbar.
        bool added = itemStorage.TryAddItem(
            selectedItem,
            batchAmount,
            outputQuality
        );

        if (!added)
        {
            // Restore ingredients if output cannot be stored.
            bool restored = itemStorage.TryAddItem(
                selectedItem,
                requiredAmount,
                selectedQuality
            );

            if (!restored)
            {
                Debug.LogError(
                    "Crop Merge: Không thể khôi phục nguyên liệu!"
                );
            }

            SetStatus("Inventory không đủ chỗ nhận thành phẩm!");
            RefreshUI();
            return;
        }

        string resultName =
            outputQuality == CropQuality.PurpleStar
            ? "Sao Tím"
            : "Sao Vàng";

        SetStatus(
            "Ghép thành công! Nhận "
            + batchAmount + " "
            + selectedItem.itemName
            + " " + resultName
        );

        // Keep selection but refresh available amount.
        int remaining = itemStorage.CountItem(
            selectedItem,
            selectedQuality
        );

        if (remaining < ITEMS_PER_MERGE)
        {
            ClearSelection();
        }
        else
        {
            batchAmount = Mathf.Min(
                batchAmount,
                remaining / ITEMS_PER_MERGE
            );

            RefreshUI();
        }

        Debug.Log(
            "[Crop Merge] Thành công: "
            + requiredAmount + " nguyên liệu -> "
            + batchAmount + " thành phẩm."
        );
    }

    // =========================================
    // REFRESH UI
    // =========================================

    private void RefreshUI()
    {
        bool hasItem = HasSelection;

        if (inputIcon != null)
        {
            inputIcon.sprite =
                hasItem ? selectedItem.icon : null;

            inputIcon.enabled = hasItem;
        }

        if (inputNameText != null)
        {
            inputNameText.text =
                hasItem ? selectedItem.itemName : "Chưa chọn";
        }

        if (inputQualityBadge != null)
        {
            Sprite badge = hasItem
                ? CropQualityUtility.LoadDefaultIcon(selectedQuality)
                : null;

            inputQualityBadge.sprite = badge;
            inputQualityBadge.enabled = badge != null;
        }

        int available = hasItem
            ? itemStorage.CountItem(selectedItem, selectedQuality)
            : 0;

        int required = batchAmount * ITEMS_PER_MERGE;

        if (inputAmountText != null)
        {
            inputAmountText.text = hasItem
                ? required + " / " + available
                : "0 / 0";
        }

        if (batchAmountText != null)
        {
            batchAmountText.text = batchAmount.ToString();
        }

        if (resultIcon != null)
        {
            resultIcon.sprite =
                hasItem ? selectedItem.icon : null;

            resultIcon.enabled = hasItem;
        }

        if (resultNameText != null)
        {
            resultNameText.text = hasItem
                ? selectedItem.itemName
                : "Thành phẩm";
        }

        if (resultQualityBadge != null)
        {
            Sprite badge = hasItem
                ? CropQualityUtility.LoadDefaultIcon(ResultQuality)
                : null;

            resultQualityBadge.sprite = badge;
            resultQualityBadge.enabled = badge != null;
        }

        if (resultAmountText != null)
        {
            resultAmountText.text =
                hasItem ? batchAmount.ToString() : "0";
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}
