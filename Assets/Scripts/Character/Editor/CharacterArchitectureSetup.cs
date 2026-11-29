using System.IO;
using HutongGames.PlayMaker;
using PawPawGo.Character;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PawPawGo.Character.Editor
{
    public static class CharacterArchitectureSetup
    {
        const string StatsPath = "Assets/Data/Character/CharacterStats_Default.asset";
        const string GroundMaterialPath = "Assets/Data/Character/Ground.mat";
        const string BodyMaterialPath = "Assets/Data/Character/PlayerBody.mat";
        const string PrefabPath = "Assets/Prefabs/Player.prefab";
        const string ScenePath = "Assets/Scenes/CharacterSandbox.unity";
        const string InputAssetPath = "Assets/InputSystem_Actions.inputactions";

        public static string Setup()
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            if (actions == null)
                return $"找不到输入资源：{InputAssetPath}";

            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Character");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Scenes");

            var stats = LoadOrCreateStats();
            var groundMaterial = LoadOrCreateMaterial(GroundMaterialPath, new Color(0.45f, 0.52f, 0.38f));
            var bodyMaterial = LoadOrCreateMaterial(BodyMaterialPath, new Color(0.93f, 0.78f, 0.55f));

            EditorSceneManager.SaveOpenScenes();

            GameObject temp = null;
            try
            {
                temp = BuildPlayerObject(stats, actions, bodyMaterial);
                var prefab = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
                BuildSandbox(prefab, groundMaterial, stats);
            }
            finally
            {
                if (temp != null)
                    Object.DestroyImmediate(temp);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "ok: 已生成 Player 预制体、CharacterStats_Default，以及场景 CharacterSandbox。Play 后用 WASD 或手柄左摇杆移动。";
        }

        static CharacterStats LoadOrCreateStats()
        {
            var stats = AssetDatabase.LoadAssetAtPath<CharacterStats>(StatsPath);
            if (stats != null)
            {
                EditorUtility.SetDirty(stats);
                return stats;
            }

            stats = ScriptableObject.CreateInstance<CharacterStats>();
            AssetDatabase.CreateAsset(stats, StatsPath);
            return stats;
        }

        static Material LoadOrCreateMaterial(string path, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader != null ? shader : Shader.Find("Standard"))
            {
                color = color
            };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static GameObject BuildPlayerObject(CharacterStats stats, InputActionAsset actions, Material bodyMaterial)
        {
            var root = new GameObject("Player");
            var controller = root.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 1f, 0f);
            controller.stepOffset = 0.3f;
            var driver = root.AddComponent<CharacterDriver>();

            var inputRoot = CreateChild(root.transform, "Input");
            var input = inputRoot.AddComponent<PlayerInputReader>();

            var behaviorRoot = CreateChild(root.transform, "Behavior");
            var vitals = behaviorRoot.AddComponent<CharacterVitals>();
            var move = behaviorRoot.AddComponent<MoveAbility>();
            var abilities = behaviorRoot.AddComponent<AbilityController>();

            var locomotionRoot = CreateChild(root.transform, "Locomotion");
            var motor = locomotionRoot.AddComponent<CharacterMotor>();
            var locomotionFsm = locomotionRoot.AddComponent<PlayMakerFSM>();
            var locomotion = locomotionRoot.AddComponent<LocomotionPresenter>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<CapsuleCollider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            body.GetComponent<MeshRenderer>().sharedMaterial = bodyMaterial;

            BuildLocomotionFsm(locomotionFsm);
            AssignReferences(input, motor, vitals, move, abilities, locomotion, driver, controller, stats, actions, locomotionFsm);
            return root;
        }

        static void AssignReferences(
            PlayerInputReader input,
            CharacterMotor motor,
            CharacterVitals vitals,
            MoveAbility move,
            AbilityController abilities,
            LocomotionPresenter locomotion,
            CharacterDriver driver,
            CharacterController controller,
            CharacterStats stats,
            InputActionAsset actions,
            PlayMakerFSM locomotionFsm)
        {
            SetObject(input, "actions", actions);
            SetObject(motor, "controller", controller);
            SetObject(motor, "stats", stats);
            SetObject(vitals, "stats", stats);
            SetObject(abilities, "stats", stats);
            SetObject(abilities, "motor", motor);
            SetObject(abilities, "vitals", vitals);
            SetObject(locomotion, "stats", stats);
            SetObject(locomotion, "locomotionFsm", locomotionFsm);
            SetObject(driver, "input", input);
            SetObject(driver, "abilities", abilities);
            SetObject(driver, "motor", motor);
            SetObject(driver, "locomotion", locomotion);

            var serialized = new SerializedObject(abilities);
            var list = serialized.FindProperty("abilityComponents");
            if (list == null)
            {
                Debug.LogError("能力列表字段不存在。");
                return;
            }

            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = move;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetObject(Object target, string fieldName, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"{target.GetType().Name} 上没有字段 {fieldName}。");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildLocomotionFsm(PlayMakerFSM fsmComponent)
        {
            var fsm = fsmComponent.Fsm;
            fsm.Name = LocomotionVariables.FsmName;
            fsmComponent.FsmName = LocomotionVariables.FsmName;

            var speed = new FsmFloat(LocomotionVariables.Speed) { UseVariable = false, Value = 0f };
            var threshold = new FsmFloat(LocomotionVariables.WalkThreshold) { UseVariable = false, Value = 0.1f };
            fsm.Variables.FloatVariables = new[] { speed, threshold };

            var toWalk = new FsmEvent(LocomotionVariables.ToWalk);
            var toIdle = new FsmEvent(LocomotionVariables.ToIdle);
            fsm.Events = new[] { toWalk, toIdle };

            var idle = new FsmState(fsm)
            {
                Name = LocomotionVariables.IdleState,
                Position = new Rect(80f, 140f, 140f, 32f)
            };
            var walk = new FsmState(fsm)
            {
                Name = LocomotionVariables.WalkState,
                Position = new Rect(380f, 140f, 140f, 32f)
            };

            idle.Actions = new FsmStateAction[]
            {
                CreateGate(speedName: LocomotionVariables.Speed, leaveWhenAbove: true, leaveEvent: toWalk)
            };
            walk.Actions = new FsmStateAction[]
            {
                CreateGate(speedName: LocomotionVariables.Speed, leaveWhenAbove: false, leaveEvent: toIdle)
            };
            idle.SaveActions();
            walk.SaveActions();

            idle.Transitions = new[]
            {
                new FsmTransition { FsmEvent = toWalk, ToState = LocomotionVariables.WalkState }
            };
            walk.Transitions = new[]
            {
                new FsmTransition { FsmEvent = toIdle, ToState = LocomotionVariables.IdleState }
            };

            fsm.States = new[] { idle, walk };
            fsm.StartState = LocomotionVariables.IdleState;
            EditorUtility.SetDirty(fsmComponent);
            NameFloatVariable(fsmComponent, 0, LocomotionVariables.Speed);
            NameFloatVariable(fsmComponent, 1, LocomotionVariables.WalkThreshold);
        }

        static void NameFloatVariable(PlayMakerFSM fsmComponent, int index, string variableName)
        {
            var serialized = new SerializedObject(fsmComponent);
            var floats = serialized.FindProperty("fsm.variables.floatVariables");
            if (floats == null || index >= floats.arraySize)
            {
                Debug.LogError($"运动状态机没有第 {index + 1} 个浮点变量。");
                return;
            }

            var name = floats.GetArrayElementAtIndex(index).FindPropertyRelative("name");
            if (name == null)
            {
                Debug.LogError("运动状态机浮点变量没有 name 字段。");
                return;
            }

            name.stringValue = variableName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static LocomotionSpeedGate CreateGate(string speedName, bool leaveWhenAbove, FsmEvent leaveEvent)
        {
            return new LocomotionSpeedGate
            {
                speed = new FsmFloat(speedName) { UseVariable = true },
                walkThreshold = new FsmFloat(LocomotionVariables.WalkThreshold) { UseVariable = true },
                leaveWhenAbove = leaveWhenAbove,
                leaveEvent = leaveEvent
            };
        }

        static void BuildSandbox(GameObject prefab, Material groundMaterial, CharacterStats stats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.transform.position = new Vector3(0f, 0.05f, 0f);

            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
            }

            var follow = camera.gameObject.GetComponent<TopDownFollowCamera>();
            if (follow == null)
                follow = camera.gameObject.AddComponent<TopDownFollowCamera>();

            SetObject(follow, "target", player.transform);
            SetObject(follow, "stats", stats);
            var offset = stats.CameraOffset;
            camera.transform.position = player.transform.position + offset;
            camera.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);

            var reader = player.GetComponentInChildren<PlayerInputReader>();
            SetObject(reader, "yawSource", camera.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static GameObject CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
