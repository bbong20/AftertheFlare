using UnityEngine;

public class TargetBuoy : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.name.Contains("Projectile"))
        {
            Destroy(gameObject); // 포탄에 맞으면 표적 부표 파괴
        }
    }
}
