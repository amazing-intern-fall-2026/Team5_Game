
using UnityEngine;

public class CropMergeInteractable : MonoBehaviour
{
    [Header("Crop Merge UI")]
    [SerializeField] private GameObject mergePanel;

    private bool playerInRange;

    private void Start()
    {
        if (mergePanel != null)
            mergePanel.SetActive(false);
    }

    private void Update()
    {
        if (playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (mergePanel != null)
            {
                bool isOpen = mergePanel.activeSelf;
                mergePanel.SetActive(!isOpen);
            }
        }

        // Đóng giao diện bằng ESC
        if (mergePanel != null &&
            mergePanel.activeSelf &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            mergePanel.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;

            if (mergePanel != null)
                mergePanel.SetActive(false);
        }
    }
}
