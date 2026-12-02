
using UnityEngine;
using UnityEngine.InputSystem;

public class FarmExpansionZone : MonoBehaviour
{
    [Header("Expansion Settings")]
    [SerializeField] private string expansionID = "Expansion1";
    [SerializeField] private string expansionName = "Farm Expansion 1";

    [Header("Interaction")]
    [SerializeField] private Key interactionKey = Key.E;

    private bool playerInRange;

    private void Update()
    {
        if (!playerInRange || Keyboard.current == null)
            return;

        if (Keyboard.current[interactionKey].wasPressedThisFrame)
        {
            BuyExpansion();
        }
    }

    private void BuyExpansion()
    {
        if (FarmExpansionManager.Instance == null)
        {
            Debug.LogWarning("Không tìm thấy FarmExpansionManager!");
            return;
        }

        if (FarmExpansionManager.Instance.IsUnlocked(expansionID))
        {
            Debug.Log(expansionName + " đã được mở!");
            return;
        }

        int price = FarmExpansionManager.Instance.GetPrice(expansionID);

        Debug.Log("Nhấn E mua " + expansionName + " - Giá: " + price + " Gold");

        if (FarmExpansionManager.Instance.TryUnlock(expansionID))
        {
            Debug.Log("MUA THÀNH CÔNG: " + expansionName);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;

            if (!FarmExpansionManager.Instance.IsUnlocked(expansionID))
            {
                Debug.Log("Đến gần đất " + expansionName
                    + " - Nhấn E để mua!");
            }
            else
            {
                Debug.Log(expansionName + " đã được mở!");
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }
}
