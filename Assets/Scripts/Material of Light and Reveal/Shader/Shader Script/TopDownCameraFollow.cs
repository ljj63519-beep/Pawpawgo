using UnityEngine;

[ExecuteAlways]
public class TopDownCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target; // 拖入 Player
    [SerializeField] private float height = 50f;

    private void LateUpdate()
    {
        if (target == null) return;
        // 保持 XZ 与玩家一致，垂直高度保持 height 不变，方向保持 (90, 0, 0) 正俯视
        transform.position = new Vector3(target.position.x, target.position.y + height, target.position.z);
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }
}
