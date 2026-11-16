
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class WindowNightController : MonoBehaviour
{
    [Header("Night Windows")]
    [SerializeField] private GameObject[] nightWindows;

    [Header("Window Lights")]
    [SerializeField] private Light2D[] windowLights;

    public void SetNight(bool isNight)
    {
        // Bat/tat cua so ban dem
        foreach (GameObject window in nightWindows)
        {
            if (window != null)
                window.SetActive(isNight);
        }

        // Bat/tat anh sang
        foreach (Light2D light in windowLights)
        {
            if (light != null)
                light.enabled = isNight;
        }
    }

    private void Start()
    {
        SetNight(true);
    }

    // Kiem tra ban dem trong Inspector
    [ContextMenu("Test Night")]
    private void TestNight()
    {
        SetNight(true);
    }

    // Kiem tra ban ngay trong Inspector
    [ContextMenu("Test Day")]
    private void TestDay()
    {
        SetNight(false);
    }
}
