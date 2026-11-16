
using UnityEngine;

public class CropMergeSystem : MonoBehaviour
{
    // Ghép 4 Lúa thường thành 1 Lúa Tím
    public bool MergeNormalRice(
        ref int normalRice,
        ref int purpleRice)
    {
        if (normalRice < 4)
        {
            Debug.Log("Không đủ Lúa thường!");
            return false;
        }

        normalRice -= 4;
        purpleRice += 1;

        Debug.Log("Ghép thành công: 1 Lúa Tím!");
        return true;
    }

    // Ghép 4 Lúa Tím thành 1 Lúa Vàng
    public bool MergePurpleRice(
        ref int purpleRice,
        ref int goldenRice)
    {
        if (purpleRice < 4)
        {
            Debug.Log("Không đủ Lúa Tím!");
            return false;
        }

        purpleRice -= 4;
        goldenRice += 1;

        Debug.Log("Ghép thành công: 1 Lúa Vàng!");
        return true;
    }
}
