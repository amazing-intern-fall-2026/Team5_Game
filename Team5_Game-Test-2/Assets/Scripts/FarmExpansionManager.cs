
using UnityEngine;

public class FarmExpansionManager : MonoBehaviour
{
    public static FarmExpansionManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CoinManager coinManager;

    [Header("Expansion Prices")]
    [SerializeField] private int expansion1Price = 500;
    [SerializeField] private int expansion2Price = 1500;
    [SerializeField] private int expansion3Price = 3000;

    private const string SavePrefix = "FarmExpansion_";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (coinManager == null)
            coinManager = FindFirstObjectByType<CoinManager>();
    }

    public bool IsUnlocked(string expansionID)
    {
        // Khu đất ban đầu luôn được mở
        if (expansionID == "Initial")
            return true;

        return PlayerPrefs.GetInt(SavePrefix + expansionID, 0) == 1;
    }

    public int GetPrice(string expansionID)
    {
        switch (expansionID)
        {
            case "Expansion1":
                return expansion1Price;

            case "Expansion2":
                return expansion2Price;

            case "Expansion3":
                return expansion3Price;

            default:
                return -1;
        }
    }

    public bool TryUnlock(string expansionID)
    {
        if (IsUnlocked(expansionID))
        {
            Debug.Log("Khu đất này đã được mở rồi!");
            return false;
        }

        if (coinManager == null)
        {
            Debug.LogWarning("Không tìm thấy CoinManager!");
            return false;
        }

        int price = GetPrice(expansionID);

        if (price < 0)
        {
            Debug.LogWarning("Expansion ID không hợp lệ!");
            return false;
        }

        if (!coinManager.TrySpendCoins(price))
        {
            Debug.Log("Không đủ Gold để mua đất!");
            return false;
        }

        PlayerPrefs.SetInt(SavePrefix + expansionID, 1);
        PlayerPrefs.Save();

        Debug.Log("Đã mở rộng thành công: " + expansionID);
        return true;
    }
}
