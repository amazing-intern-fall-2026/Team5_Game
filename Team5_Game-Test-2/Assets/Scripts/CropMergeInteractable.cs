
using UnityEngine;

public class CropMergeInteractable : MonoBehaviour
{
    [SerializeField] private GameObject mergePanel;

    private bool playerInRange;

    void Start()
    {
        if (mergePanel != null)
            mergePanel.SetActive(false);
        else
            Debug.LogError("Chua gan Merge Panel!");
    }

    void Update()
    {
        if (playerInRange &&
            Input.GetKeyDown(KeyCode.E))
        {
            if (mergePanel != null)
            {
                bool isOpen = mergePanel.activeSelf;
                mergePanel.SetActive(!isOpen);
                Debug.Log("CropMerge UI: " + !isOpen);
            }
        }

        if (mergePanel != null &&
            mergePanel.activeSelf &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            mergePanel.SetActive(false);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            Debug.Log("Player vao vung CropMerge");
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;

            if (mergePanel != null)
                mergePanel.SetActive(false);
        }
    }
}
