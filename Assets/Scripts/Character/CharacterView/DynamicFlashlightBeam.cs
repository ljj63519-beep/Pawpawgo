using Sirenix.OdinInspector;
using UnityEngine;

[TypeInfoBox("DynamicFlashlightBeam:光圈和网格形成")]
[DefaultExecutionOrder(100)]
public class DynamicFlashlightBeam : MonoBehaviour
{
    #region 子网格渲染器引用
    [Title("子网格渲染器引用", "控制手电筒光束的可见与遮罩网格渲染", TitleAlignments.Left)]
    [InfoBox("Visual Mesh Filter: 负责渲染玩家可见的真实手电筒光束网格。\nMask Mesh Filter: 负责渲染用于遮挡或其他逻辑检测的隐藏网格(FOV camera形成)")]
    [SerializeField] private MeshFilter visualMeshFilter;
    [SerializeField] private MeshFilter maskMeshFilter;
    #endregion

    #region 扇形手电筒参数
    [Title("扇形手电筒参数")]
    [InfoBox("Max Distance: 手电筒主光束的最大物理投射距离\nInner Arc Radius: 扇形光束原点处的内弧半径（防止手电筒发光点陷入自身模型穿模）\nSpot Angle: 手电筒的照射夹角，控制光照范围的宽窄。\nSpot Segments: 扇形圆弧的细分数。")]
    [Min(0.1f)]
    [SerializeField] private float maxDistance = 15f;

    [Min(0.01f)]
    [SerializeField] private float innerArcRadius = 0.5f;

    [Range(1f, 180f)]
    [SerializeField] private float spotAngle = 60f;

    [Min(3)]
    [SerializeField] private int spotSegments = 24;

    public float MaxDistance => maxDistance;
    public float InnerArcRadius => innerArcRadius;
    public float SpotAngle => spotAngle;
    public int SpotSegments => spotSegments;
    #endregion

    #region 玩家脚下近身圆圈参数
    [Title("Player脚下近身圆圈参数", "Player周围始终处于被照亮状态的圆形区域", TitleAlignments.Left)]
    [InfoBox("Inner Radius: 玩家脚下近身光圈的半径大小，玩家自身周围一圈始终可见\nCircle Segments: 近身圆形网格的细分数，圆的圆滑度")]
    [Min(0.1f)]
    [SerializeField] private float innerRadius = 2.5f;

    [Min(3)]
    [SerializeField] private int circleSegments = 24;

    public float InnerRadius => innerRadius;
    #endregion

    #region 检测与防抖
    [Title("防抖检测", "控制光束遇到障碍物时的物理检测与网格形变平滑度", TitleAlignments.Left)]
    [InfoBox("Obstacle Mask: 射线检测会发生碰撞的障碍物图层，决定光束会被哪些物体阻挡并缩短\nSurface Offset: 光束撞击墙面后向后收缩的安全距离，防止光束网格与墙面紧贴产生闪烁冲突\nSmooth Speed: 光束伸缩形变时的平滑过渡速度(数值越大，遇到障碍物收缩反应越快)")]
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Min(0f)]
    [SerializeField] private float surfaceOffset = 0.05f;

    [Min(0.1f)]
    [SerializeField] private float smoothSpeed = 30f;
    #endregion

    private Mesh beamMesh;
    private float[] circleCurrentDists;
    private float[] spotCurrentDists;

    private bool suppressSpotBeam;
    private bool initialized;
    private int lastCircleSegments;
    private int lastSpotSegments;

    private void Awake()
    {
        ResolveMeshFilters();
        InitializeMesh();
    }

    private void OnEnable()
    {
        if (Application.isPlaying)
        {
            ResolveMeshFilters();
            InitializeMesh();
        }
    }

    private void OnValidate()
    {
        maxDistance = Mathf.Max(0.1f, maxDistance);
        innerArcRadius = Mathf.Clamp(innerArcRadius, 0.01f, maxDistance);

        spotAngle = Mathf.Clamp(spotAngle, 1f, 180f);
        spotSegments = Mathf.Max(3, spotSegments);
        circleSegments = Mathf.Max(3, circleSegments);
        innerRadius = Mathf.Max(0.1f, innerRadius);
        smoothSpeed = Mathf.Max(0.1f, smoothSpeed);
        surfaceOffset = Mathf.Max(0f, surfaceOffset);
    }

    private void ResolveMeshFilters()
    {
        if (visualMeshFilter == null)
        {
            Transform child = transform.Find("VisualBeam");

            if (child != null)
                visualMeshFilter = child.GetComponent<MeshFilter>();
        }

        if (maskMeshFilter == null)
        {
            Transform child = transform.Find("MaskBeam");

            if (child != null)
                maskMeshFilter = child.GetComponent<MeshFilter>();
        }

        if (visualMeshFilter == null)
        {
            Debug.LogError(
                "DynamicFlashlightBeam: 找不到 VisualBeam MeshFilter。"
                + "请在 Inspector 中手动绑定。",
                this);
        }

        if (maskMeshFilter == null)
        {
            Debug.LogError(
                "DynamicFlashlightBeam: 找不到 MaskBeam MeshFilter。"
                + "请在 Inspector 中手动绑定。",
                this);
        }
    }

    private void InitializeMesh()
    {
        if (initialized &&
            beamMesh != null &&
            lastCircleSegments == circleSegments &&
            lastSpotSegments == spotSegments)
        {
            return;
        }

        if (beamMesh == null)
        {
            beamMesh = new Mesh
            {
                name = "CombinedLightMesh"
            };

            beamMesh.MarkDynamic();
        }

        lastCircleSegments = circleSegments;
        lastSpotSegments = spotSegments;

        circleCurrentDists = new float[circleSegments];
        spotCurrentDists = new float[spotSegments + 1];

        for (int i = 0; i < circleSegments; i++)
            circleCurrentDists[i] = innerRadius;

        for (int i = 0; i <= spotSegments; i++)
            spotCurrentDists[i] = maxDistance;

        initialized = true;

        AssignMesh();

        // 调试打印功能已移除
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying)
            return;

        ResolveMeshFilters();
        InitializeMesh();

        if (visualMeshFilter == null || maskMeshFilter == null)
            return;

        GenerateCombinedMesh();
        AssignMesh();
    }

    private void AssignMesh()
    {
        if (beamMesh == null)
            return;

        if (visualMeshFilter != null)
            visualMeshFilter.sharedMesh = beamMesh;

        if (maskMeshFilter != null)
            maskMeshFilter.sharedMesh = beamMesh;
    }

    public void SetSpotBeamSuppressed(bool suppressed)
    {
        suppressSpotBeam = suppressed;
    }

    private void GenerateCombinedMesh()
    {
        if (beamMesh == null ||
            circleCurrentDists == null ||
            spotCurrentDists == null)
        {
            return;
        }

        beamMesh.Clear();

        int circleVertCount = 1 + circleSegments;
        int spotStartIdx = circleVertCount;
        int spotVertCount = (spotSegments + 1) * 2;

        int totalVertices = circleVertCount + spotVertCount;

        Vector3[] vertices = new Vector3[totalVertices];
        Vector2[] uvs = new Vector2[totalVertices];

        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;

        // --------------------------------------------------
        // 1. 玩家脚下的圆形区域
        // --------------------------------------------------

        vertices[0] = Vector3.zero;
        uvs[0] = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < circleSegments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / circleSegments;

            Vector3 localDir = new Vector3(
                Mathf.Cos(angle),
                0f,
                Mathf.Sin(angle));

            Vector3 worldDir =
                transform.TransformDirection(localDir).normalized;

            float targetDist = innerRadius;

            if (Physics.Raycast(
                rayOrigin,
                worldDir,
                out RaycastHit hit,
                innerRadius,
                obstacleMask,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.distance > 0.2f)
                {
                    targetDist = Mathf.Max(
                        0.1f,
                        hit.distance - surfaceOffset);
                }
            }

            circleCurrentDists[i] = Mathf.Lerp(
                circleCurrentDists[i],
                targetDist,
                Time.deltaTime * smoothSpeed);

            int vertIndex = 1 + i;

            vertices[vertIndex] =
                localDir * circleCurrentDists[i];

            uvs[vertIndex] = new Vector2(
                localDir.x * 0.5f + 0.5f,
                localDir.z * 0.5f + 0.5f);
        }

        // --------------------------------------------------
        // 2. 前方扇形区域
        // --------------------------------------------------

        float halfAngle = spotAngle * 0.5f;

        for (int i = 0; i <= spotSegments; i++)
        {
            float currentAngle =
                -halfAngle +
                (spotAngle / spotSegments) * i;

            Quaternion rotation =
                Quaternion.Euler(0f, currentAngle, 0f);

            Vector3 localDir =
                rotation * Vector3.forward;

            Vector3 worldDir =
                transform.TransformDirection(localDir).normalized;

            Vector3 innerStartPosWorld =
                rayOrigin + worldDir * innerArcRadius;

            Vector3 innerStartPosLocal =
                localDir * innerArcRadius;

            float rayMaxDist =
                Mathf.Max(0.1f, maxDistance - innerArcRadius);

            float targetDist;

            if (suppressSpotBeam)
            {
                targetDist = innerArcRadius;
            }
            else
            {
                targetDist = maxDistance;

                if (Physics.Raycast(
                    innerStartPosWorld,
                    worldDir,
                    out RaycastHit hit,
                    rayMaxDist,
                    obstacleMask,
                    QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance > 0.1f)
                    {
                        targetDist = innerArcRadius +
                            Mathf.Max(
                                0.05f,
                                hit.distance - surfaceOffset);
                    }
                }
            }

            spotCurrentDists[i] = Mathf.Lerp(
                spotCurrentDists[i],
                targetDist,
                Time.deltaTime * smoothSpeed);

            int innerVertIdx = spotStartIdx + i * 2;
            int outerVertIdx = innerVertIdx + 1;

            float uProgress = (float)i / spotSegments;

            vertices[innerVertIdx] = innerStartPosLocal;
            vertices[outerVertIdx] =
                localDir * spotCurrentDists[i];

            uvs[innerVertIdx] = new Vector2(uProgress, 0f);
            uvs[outerVertIdx] = new Vector2(uProgress, 1f);
        }

        // --------------------------------------------------
        // 3. 构建三角形
        // 所有面朝上，供从上方观察的 Mask 相机使用
        // --------------------------------------------------

        int circleTriCount = circleSegments * 3;
        int spotTriCount = spotSegments * 6;

        int[] triangles = new int[
            circleTriCount + spotTriCount];

        int triIndex = 0;

        // 圆圈：保持朝上绕序
        for (int i = 0; i < circleSegments; i++)
        {
            int current = 1 + i;
            int next = 1 + ((i + 1) % circleSegments);

            triangles[triIndex++] = 0;
            triangles[triIndex++] = next;
            triangles[triIndex++] = current;
        }

        // 扇形：反转原先的绕序，修正朝下法线的问题
        for (int i = 0; i < spotSegments; i++)
        {
            int currentInner = spotStartIdx + i * 2;
            int currentOuter = currentInner + 1;
            int nextInner = currentInner + 2;
            int nextOuter = currentInner + 3;

            triangles[triIndex++] = currentInner;
            triangles[triIndex++] = currentOuter;
            triangles[triIndex++] = nextOuter;

            triangles[triIndex++] = currentInner;
            triangles[triIndex++] = nextOuter;
            triangles[triIndex++] = nextInner;
        }

        beamMesh.vertices = vertices;
        beamMesh.uv = uvs;
        beamMesh.triangles = triangles;

        beamMesh.RecalculateNormals();
        beamMesh.RecalculateBounds();
    }

    public bool IsInLightArea(
        Vector3 targetPosition,
        bool checkObstacles = true)
    {
        Vector3 toTarget = targetPosition - transform.position;

        Vector3 toTargetXZ =
            Vector3.ProjectOnPlane(toTarget, Vector3.up);

        float distance = toTargetXZ.magnitude;

        if (distance <= 0.001f)
            return true;

        Vector3 direction = toTargetXZ / distance;
        Vector3 rayOrigin =
            transform.position + Vector3.up * 0.5f;

        // 玩家脚下的圆形区域优先判断
        if (distance <= innerRadius)
        {
            if (!checkObstacles)
                return true;

            if (!Physics.Raycast(
                rayOrigin,
                direction,
                distance,
                obstacleMask,
                QueryTriggerInteraction.Ignore))
            {
                return true;
            }
        }

        if (suppressSpotBeam)
            return false;

        if (distance > maxDistance)
            return false;

        Vector3 forwardXZ = Vector3.ProjectOnPlane(
            transform.forward,
            Vector3.up).normalized;

        float angle = Vector3.Angle(forwardXZ, direction);

        if (angle > spotAngle * 0.5f)
            return false;

        if (!checkObstacles)
            return true;

        return !Physics.Raycast(
            rayOrigin,
            direction,
            distance,
            obstacleMask,
            QueryTriggerInteraction.Ignore);
    }

    private void OnDestroy()
    {
        if (beamMesh == null)
            return;

        if (Application.isPlaying)
            Destroy(beamMesh);
        else
            DestroyImmediate(beamMesh);
    }
}