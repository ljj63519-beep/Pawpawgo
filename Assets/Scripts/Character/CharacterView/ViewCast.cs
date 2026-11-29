using UnityEngine;
using UnityEngine.InputSystem;
using Sirenix.OdinInspector;

[TypeInfoBox("ViewCast 手电筒及动态鼠标光圈控制系统\n负责角色朝向旋转、贴墙平滑收缩、视角防穿模以及墙面黑暗区光圈显形。")]
public class ViewCast : MonoBehaviour
{
    #region 系统组件配置

    [TabGroup("ComponentTabs", "基础配置", SdfIconType.GearFill)]
    [Title("核心组件", "运行时必须绑定的基础组件(必须绑定主摄像机)", TitleAlignments.Left)]
    [Required("必须绑定主摄像机")]
    [SerializeField] private Camera mainCamera;

    [TabGroup("ComponentTabs", "手电筒与光束", SdfIconType.LightbulbFill)]
    [Required("必须指定手电筒 Transform 节点")]
    [Title("手电筒参数", "flashlightTransform手电筒发光点与旋转中心", TitleAlignments.Left)]
    [SerializeField] private Transform flashlightTransform;

    [TabGroup("ComponentTabs", "手电筒与光束")]
    [Title("", "spotLight发射光线的Light组件", TitleAlignments.Left)]
    [SerializeField] private Light spotLight;

     private Transform coneBeamMesh;//光束网络，会在DynamicFlashlightBeam中生成

    [TabGroup("ComponentTabs", "手电筒与光束")]
    [Title("", "maxDistance 手电筒的最大极限照射距离(大于0)", TitleAlignments.Left)]
    [SerializeField, Min(0f)] private float maxDistance = 50f;

    [TabGroup("ComponentTabs", "手电筒与光束")]
    [Title("", "手电筒前向射线检测障碍物的图层, raycastMask取消勾线的图层光线会穿过", TitleAlignments.Left)]
    [SerializeField] private LayerMask raycastMask = ~0;

    [TabGroup("ComponentTabs", "贴墙与防穿模", SdfIconType.ShieldShaded)]
    [Title("贴墙收缩与防穿模(应对近距离障碍物的视觉平滑处理)", "wallCancelDistance光源中心与墙壁之间的最小临界距离", TitleAlignments.Left)]
    [Tooltip("玩家贴墙收缩时的极限距离")]
    [SerializeField, Range(0.1f, 10f)] private float wallCancelDistance = 2.0f;

    [TabGroup("ComponentTabs", "贴墙与防穿模")]
    [Title("", "wallDetectRadius:该距离内检测到墙壁时候将不再投射光线，玩家Player穿模", TitleAlignments.Left)]
    [Tooltip("障碍物检测 SphereCast 的球体半径")]
    [SerializeField, Range(0.01f, 2f)] private float wallDetectRadius = 0.25f;

    [TabGroup("ComponentTabs", "贴墙与防穿模")]
    [Title("", "beamShrinkSpeed:扇形光线收缩速度,便于平滑过度", TitleAlignments.Left)]
    [Tooltip("光束平滑收缩过渡速度")]
    [SerializeField] private float beamShrinkSpeed = 10f;

    [TabGroup("ComponentTabs", "贴墙与防穿模")]
    [Title("", "originBackOffset:贴膜处理，防止player贴膜时候产生的光线照射异常", TitleAlignments.Left)]
    [Tooltip("为防止靠墙时原点落入碰撞体内部而施加的后退安全偏移量")]
    [SerializeField] private float originBackOffset = 0.3f;

    [TabGroup("ComponentTabs", "贴墙与防穿模")]
    [Title("", "DynamicFlashlightBeam生成动态扇形网络，这里放入生成脚本", TitleAlignments.Left)]
    [SerializeField] private DynamicFlashlightBeam dynamicBeam;

    [TabGroup("ComponentTabs", "鼠标 UI 光圈", SdfIconType.CursorFill)]
    [Title("屏幕光圈 UI 配置", "cursorCanvas控制 Hover 墙面时出现的 UI 样式", TitleAlignments.Left)]
    [SerializeField] private Canvas cursorCanvas;

    [TabGroup("ComponentTabs", "鼠标 UI 光圈")]
    [Title("", "cursorCanvas控制 Hover 墙面时出现的 UI 样式", TitleAlignments.Left)]
    [SerializeField] private RectTransform cursorCircleUI;

    [TabGroup("ComponentTabs", "鼠标 UI 光圈")]
    [Title("", "cursorDiameterPixels 表示生成的圆形光斑在屏幕上的像素大小)", TitleAlignments.Left)]
    [SerializeField, Range(20f, 500f)] private float cursorDiameterPixels = 180f;

    [TabGroup("ComponentTabs", "鼠标 UI 光圈")]
    [Title("", "cursorEdgeSoftnessPixels控制光圈边缘的模糊宽度)", TitleAlignments.Left)]
    [SerializeField, Range(0f, 20f)] private float cursorEdgeSoftnessPixels = 5f;

    [TabGroup("ComponentTabs", "鼠标 UI 光圈")]
    [Title("墙面检测条件", "wallMask仅对player面对的特定 Layer 的墙面做出鼠标光圈生成的响应\n可以将对应的物品放入一个特定层", TitleAlignments.Left)]
    [Tooltip("鼠标悬停检测图层（务必仅勾选 Wall，严禁勾选 Ground）")]
    [SerializeField] private LayerMask wallMask;

    [TabGroup("ComponentTabs", "鼠标 UI 光圈")]
    [Title("", "cursorDetectDistance 判断多少距离内Player视角只面对墙\n如果cursorDetectDistance内光线只投射到墙则生成鼠标光圈 ", TitleAlignments.Left)]
    [SerializeField] private float cursorDetectDistance = 100f;

    [TabGroup("ComponentTabs", "虚拟光源", SdfIconType.SunFill)]
    [Title("", "virtualCursorLight是光圈贴合虚拟灯光的组件", TitleAlignments.Left)]
    [SerializeField] private Light virtualCursorLight;

    [TabGroup("ComponentTabs", "手电筒与光束")]
    [Title("", "cursorLightOffset:将灯光向墙外稍微推开以防出现多边形阴影炸裂的情况 ", TitleAlignments.Left)]
    [SerializeField] private float cursorLightOffset = 0.03f;

    [TabGroup("ComponentTabs", "虚拟光源")]
    [Title("光圈贴合虚拟灯光", "cursorLightIntensity:光照强度", TitleAlignments.Left)]
    [SerializeField, Range(0f, 5f)] private float cursorLightIntensity = 0.8f;

    [TabGroup("ComponentTabs", "基础配置")]
    [Title("旋转与死区", "rotationSpeed视角的旋转速度", TitleAlignments.Left)]
    [SerializeField] private float rotationSpeed = 12f;

    [TabGroup("ComponentTabs", "基础配置")]
    [Title("","deadzoneAngle视角角度旋转触发的旋转角度需求", TitleAlignments.Left)]
    [SerializeField] private float deadzoneAngle = 1.0f;

    #endregion

    #region 私有状态与 PropertyID

    [TabGroup("ComponentTabs", "运行时调试", SdfIconType.BugFill)]
    [ShowInInspector, ReadOnly, Title("运行时实时状态")]
    private Quaternion targetRotation;

    [TabGroup("ComponentTabs", "运行时调试")]
    [ShowInInspector, ReadOnly]
    private float currentLengthAnim;

    private static readonly int CursorScreenUVID = Shader.PropertyToID("_CursorScreenUV");
    private static readonly int CursorScreenRadiusID = Shader.PropertyToID("_CursorScreenRadius");
    private static readonly int CursorEdgeSoftnessID = Shader.PropertyToID("_CursorEdgeSoftness");
    private static readonly int CursorRevealEnabledID = Shader.PropertyToID("_CursorRevealEnabled");

    #endregion

    #region Unity 生命周期

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (flashlightTransform == null)
            flashlightTransform = transform;

        targetRotation = flashlightTransform.rotation;
        currentLengthAnim = maxDistance;

        HideCursorEffects();
    }

    private void Update()
    {
        if (Mouse.current == null || mainCamera == null)
        {
            HideCursorEffects();
            return;
        }

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        // 1. 旋转玩家并计算手电筒前方光线
        Vector3? mouseGroundPos = GetMousePositionOnHorizontalPlane(mouseScreenPos);

        if (mouseGroundPos.HasValue)
        {
            UpdateFacingDirection(mouseGroundPos.Value);
            EmitLightBeamAndProcessWall();
        }

        // 2. 更新鼠标光圈（仅在黑暗未被手电筒照到的墙面激活）
        UpdateScreenCursor(mouseScreenPos);
    }

    private void OnDisable()
    {
        HideCursorEffects();
    }

    #endregion

    #region 核心逻辑控制

    private Vector3? GetMousePositionOnHorizontalPlane(Vector2 mouseScreenPos)
    {
        Ray ray = mainCamera.ScreenPointToRay(mouseScreenPos);
        Plane plane = new Plane(Vector3.up, flashlightTransform.position);

        if (plane.Raycast(ray, out float enter) && enter >= 0f)
            return ray.GetPoint(enter);

        return null;
    }

    private void UpdateFacingDirection(Vector3 targetPos)
    {
        Vector3 direction = targetPos - flashlightTransform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion newTargetRot = Quaternion.LookRotation(direction);

            if (Quaternion.Angle(targetRotation, newTargetRot) > deadzoneAngle)
            {
                targetRotation = newTargetRot;
            }
        }

        flashlightTransform.rotation = Quaternion.Slerp(
            flashlightTransform.rotation,
            targetRotation,
            Time.deltaTime * rotationSpeed
        );
    }

    private void EmitLightBeamAndProcessWall()
    {
        Vector3 castDirection = Vector3.ProjectOnPlane(flashlightTransform.forward, Vector3.up).normalized;
        Vector3 rayOrigin = flashlightTransform.position + Vector3.up * 0.5f - castDirection * originBackOffset;

        float targetRange = maxDistance;
        bool suppressFan = false;

        if (castDirection.sqrMagnitude > 0.001f)
        {
            float maxDetectDist = maxDistance + originBackOffset;

            if (Physics.SphereCast(
                rayOrigin,
                wallDetectRadius,
                castDirection,
                out RaycastHit hit,
                maxDetectDist,
                raycastMask,
                QueryTriggerInteraction.Ignore))
            {
                float realDistance = Mathf.Max(0f, hit.distance - originBackOffset);
                targetRange = realDistance;

                suppressFan = realDistance <= wallCancelDistance;

                if (suppressFan)
                    targetRange = 0f;
            }
        }

        if (dynamicBeam != null)
            dynamicBeam.SetSpotBeamSuppressed(suppressFan);

        currentLengthAnim = Mathf.MoveTowards(
            currentLengthAnim,
            targetRange,
            beamShrinkSpeed * Time.deltaTime
        );

        if (spotLight != null)
        {
            spotLight.range = currentLengthAnim;
            spotLight.enabled = currentLengthAnim > 0.1f;
        }

        if (coneBeamMesh != null)
        {
            bool visible = currentLengthAnim > 0.05f;
            coneBeamMesh.gameObject.SetActive(visible);

            if (visible)
            {
                coneBeamMesh.localRotation = Quaternion.Euler(90f, 0f, 0f);

                float progress = Mathf.Clamp01(currentLengthAnim / maxDistance);

                Vector3 scale = Vector3.one;
                scale.y = currentLengthAnim;
                scale.x = 1.5f * Mathf.Clamp01(progress * 2f);
                scale.z = 1.5f * Mathf.Clamp01(progress * 2f);

                coneBeamMesh.localScale = scale;
                coneBeamMesh.localPosition = Vector3.forward * (currentLengthAnim * 0.5f);
            }
        }
    }

    private bool IsPointLitByFlashlight(Vector3 targetPoint)
    {
        if (currentLengthAnim <= 0.1f) return false;

        Vector3 lightStart = flashlightTransform.position + Vector3.up * 0.5f;
        Vector3 dirToPoint = targetPoint - lightStart;
        float distToPoint = dirToPoint.magnitude;

        if (distToPoint > currentLengthAnim) return false;

        Vector3 forward = Vector3.ProjectOnPlane(targetRotation * Vector3.forward, Vector3.up).normalized;
        float angle = Vector3.Angle(forward,targetPoint.y - flashlightTransform.position.y < 0.3f? Vector3.ProjectOnPlane(dirToPoint, Vector3.up): dirToPoint);

        float spotAngle = spotLight != null ? spotLight.spotAngle * 0.5f : 30f;
        if (angle > spotAngle) return false;

        if (Physics.Raycast(lightStart, dirToPoint.normalized, out RaycastHit hit, distToPoint + 0.1f, raycastMask))
        {
            if (hit.distance < distToPoint - 0.2f)
            {
                return false;
            }
        }

        return true;
    }

    private void UpdateScreenCursor(Vector2 mouseScreenPos)
    {
        Ray ray = mainCamera.ScreenPointToRay(mouseScreenPos);

        bool hitWall = Physics.Raycast(
            ray,
            out RaycastHit wallHit,
            cursorDetectDistance,
            wallMask,
            QueryTriggerInteraction.Ignore
        );

        if (!hitWall || wallHit.collider.transform.root == transform.root)
        {
            HideCursorEffects();
            return;
        }
        if (dynamicBeam != null &&
    wallHit.normal.y > 0.5f &&
    Vector3.ProjectOnPlane(wallHit.point - flashlightTransform.position, Vector3.up).sqrMagnitude
        <= (dynamicBeam.InnerRadius + 0.6f) * (dynamicBeam.InnerRadius + 0.6f))
        {
            HideCursorEffects();
            return;
        }
        bool isLitByFlashlight = IsPointLitByFlashlight(wallHit.point);

        if (isLitByFlashlight)
        {
            HideCursorEffects();
            return;
        }
        
        Vector2 screenUV = new Vector2(
            mouseScreenPos.x / Mathf.Max(1, Screen.width),
            mouseScreenPos.y / Mathf.Max(1, Screen.height)
        );

        Shader.SetGlobalVector(CursorScreenUVID, new Vector4(screenUV.x, screenUV.y, Screen.width, Screen.height));
        Shader.SetGlobalFloat(CursorScreenRadiusID, cursorDiameterPixels * 0.5f);
        Shader.SetGlobalFloat(CursorEdgeSoftnessID, cursorEdgeSoftnessPixels);
        Shader.SetGlobalFloat(CursorRevealEnabledID, 1f);

        if (cursorCircleUI != null)
        {
            cursorCircleUI.gameObject.SetActive(true);

            float canvasScale = cursorCanvas != null ? Mathf.Max(0.001f, cursorCanvas.scaleFactor) : 1f;
            cursorCircleUI.sizeDelta = Vector2.one * (cursorDiameterPixels / canvasScale);

            if (cursorCanvas != null)
            {
                RectTransform canvasRect = cursorCanvas.transform as RectTransform;
                Camera canvasCamera = cursorCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cursorCanvas.worldCamera;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, mouseScreenPos, canvasCamera, out Vector2 localPoint))
                {
                    cursorCircleUI.anchoredPosition = localPoint;
                }
            }
            else
            {
                cursorCircleUI.position = mouseScreenPos;
            }
        }

        if (virtualCursorLight != null)
            virtualCursorLight.enabled = true;
        virtualCursorLight.intensity = cursorLightIntensity;
        virtualCursorLight.transform.position = wallHit.point + wallHit.normal * cursorLightOffset;

        if (virtualCursorLight.type == LightType.Spot)
        {
            virtualCursorLight.transform.rotation = Quaternion.LookRotation(-wallHit.normal, Vector3.up);
        }

        float distance = Vector3.Distance(mainCamera.transform.position, wallHit.point);
        float worldPerPixel;

        if (mainCamera.orthographic)
        {
            worldPerPixel = 2f * mainCamera.orthographicSize / Mathf.Max(1, Screen.height);
        }
        else
        {
            worldPerPixel = 2f * distance * Mathf.Tan(mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
        }

        float radiusWorld = cursorDiameterPixels * 0.5f * worldPerPixel;
        virtualCursorLight.range = Mathf.Max(0.5f, radiusWorld * 2.5f);
    }

    [Button("重置/强制隐藏所有光圈特效", ButtonSizes.Medium), GUIColor(1f, 0.4f, 0.4f)]
    private void HideCursorEffects()
    {
        if (cursorCircleUI != null)
            cursorCircleUI.gameObject.SetActive(false);

        if (virtualCursorLight != null)
            virtualCursorLight.enabled = false;

        Shader.SetGlobalFloat(CursorRevealEnabledID, 0f);
    }

    #endregion
}