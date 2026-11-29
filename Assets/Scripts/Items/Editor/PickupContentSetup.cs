using System.IO;
using System.Text;
using Linework.SoftOutline;
using PawPawGo.Character;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace PawPawGo.Items.Editor
{
    public static class PickupContentSetup
    {
        const string StatsPath = "Assets/Data/Character/CharacterStats_Default.asset";
        const string DefinitionPath = "Assets/Data/Items/PickupItem_Default.asset";
        const string MaterialPath = "Assets/Data/Items/PickupItem.mat";
        const string ItemPrefabPath = "Assets/Prefabs/PickupItem.prefab";
        const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        const string ScenePath = "Assets/Scenes/CharacterSandbox.unity";
        const string InputAssetPath = "Assets/InputSystem_Actions.inputactions";
        const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        const string OutlineSettingsPath = "Assets/Settings/PickupSoftOutlineSettings.asset";
        const uint HighlightMask = PickupHighlight.DefaultLayerMask;

        public static string Apply()
        {
            EnsureFolder("Assets/Data/Items");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Settings");

            EnsureInputActions();
            NameRenderingLayer();
            var stats = AssetDatabase.LoadAssetAtPath<CharacterStats>(StatsPath);
            if (stats == null)
                return $"找不到角色数值：{StatsPath}";

            EditorUtility.SetDirty(stats);
            var definition = LoadOrCreateDefinition();
            var material = LoadOrCreateMaterial();
            var itemPrefab = LoadOrCreateItemPrefab(definition, material);
            WirePlayer(stats);
            EnsureOutline(HighlightMask);
            PlaceItems(itemPrefab);
            AssetDatabase.SaveAssets();
            return "ok";
        }

        static void EnsureInputActions()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            if (asset == null)
                return;

            var map = asset.FindActionMap("Player", false);
            if (map == null)
                return;

            var changed = false;
            if (map.FindAction("Pickup", false) == null)
            {
                var pickup = map.AddAction("Pickup", InputActionType.Button);
                pickup.AddBinding("<Keyboard>/f").WithGroup("Keyboard&Mouse");
                changed = true;
            }

            if (map.FindAction("Drop", false) == null)
            {
                var drop = map.AddAction("Drop", InputActionType.Button);
                drop.AddBinding("<Keyboard>/e").WithGroup("Keyboard&Mouse");
                changed = true;
            }

            if (!changed)
                return;

            File.WriteAllText(InputAssetPath, asset.ToJson(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(InputAssetPath);
        }

        static void NameRenderingLayer()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;

            var serialized = new SerializedObject(assets[0]);
            var layers = serialized.FindProperty("m_RenderingLayers");
            if (layers == null || layers.arraySize <= 8)
                return;

            var slot = layers.GetArrayElementAtIndex(8);
            if (!string.IsNullOrEmpty(slot.stringValue))
                return;

            slot.stringValue = "PickupSelected";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static PickupItemDefinition LoadOrCreateDefinition()
        {
            var definition = AssetDatabase.LoadAssetAtPath<PickupItemDefinition>(DefinitionPath);
            if (definition != null)
                return definition;

            definition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            AssetDatabase.CreateAsset(definition, DefinitionPath);
            return definition;
        }

        static Material LoadOrCreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
                return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader != null ? shader : Shader.Find("Standard"))
            {
                color = new Color(0.93f, 0.55f, 0.22f)
            };
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        static GameObject LoadOrCreateItemPrefab(PickupItemDefinition definition, Material material)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPrefabPath);
            if (existing != null)
                return existing;

            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "PickupItem";
            root.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            root.GetComponent<MeshRenderer>().sharedMaterial = material;
            var collider = root.GetComponent<BoxCollider>();
            var item = root.AddComponent<PickupItem>();
            var highlight = root.AddComponent<PickupHighlight>();
            SetObject(item, "definition", definition);
            SetObject(item, "bodyCollider", collider);
            SetObject(item, "highlight", highlight);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ItemPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void WirePlayer(CharacterStats stats)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var socket = root.transform.Find("CarrySocket");
                if (socket == null)
                {
                    var socketObject = new GameObject("CarrySocket");
                    socket = socketObject.transform;
                    socket.SetParent(root.transform, false);
                    socket.localPosition = new Vector3(0f, 2.3f, 0f);
                }

                var behavior = root.transform.Find("Behavior");
                var ability = behavior.GetComponent<PickupAbility>();
                if (ability == null)
                    ability = behavior.gameObject.AddComponent<PickupAbility>();

                SetObject(ability, "stats", stats);
                SetObject(ability, "carrySocket", socket);

                var controller = behavior.GetComponent<AbilityController>();
                var serialized = new SerializedObject(controller);
                var list = serialized.FindProperty("abilityComponents");
                var alreadyListed = false;
                for (var i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == ability)
                        alreadyListed = true;
                }

                if (!alreadyListed)
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ability;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void EnsureOutline(uint mask)
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
                return;

            var settings = AssetDatabase.LoadAssetAtPath<SoftOutlineSettings>(OutlineSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<SoftOutlineSettings>();
                settings.kernelSize = 5;
                settings.hardness = 0.85f;
                AssetDatabase.CreateAsset(settings, OutlineSettingsPath);
            }

            EnsureOutlineEntry(settings, mask);

            var feature = FindSoftOutline(rendererData);
            if (feature == null)
                feature = AddSoftOutlineFeature(rendererData);

            var featureObject = new SerializedObject(feature);
            var settingsProperty = featureObject.FindProperty("settings");
            if (settingsProperty != null && settingsProperty.objectReferenceValue == null)
            {
                settingsProperty.objectReferenceValue = settings;
                featureObject.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(rendererData);
        }

        static void EnsureOutlineEntry(SoftOutlineSettings settings, uint mask)
        {
            foreach (var existing in settings.Outlines)
            {
                if (existing != null && existing.RenderingLayer.value == mask)
                    return;
            }

            var outline = ScriptableObject.CreateInstance<Outline>();
            outline.name = "SelectedItem";
            outline.color = new Color(1f, 0.86f, 0.25f, 1f);
            outline.RenderingLayer = mask;
            AssetDatabase.AddObjectToAsset(outline, settings);

            var serialized = new SerializedObject(settings);
            var list = serialized.FindProperty("outlines");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = outline;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        static SoftOutline FindSoftOutline(UniversalRendererData rendererData)
        {
            var serialized = new SerializedObject(rendererData);
            var features = serialized.FindProperty("m_RendererFeatures");
            for (var i = 0; i < features.arraySize; i++)
            {
                if (features.GetArrayElementAtIndex(i).objectReferenceValue is SoftOutline outline)
                    return outline;
            }

            return null;
        }

        static SoftOutline AddSoftOutlineFeature(UniversalRendererData rendererData)
        {
            var feature = ScriptableObject.CreateInstance<SoftOutline>();
            feature.name = "Soft Outline";
            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var serialized = new SerializedObject(rendererData);
            var features = serialized.FindProperty("m_RendererFeatures");
            var map = serialized.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return feature;
        }

        static void PlaceItems(GameObject prefab)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                EditorSceneManager.SaveOpenScenes();
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            PlaceItem(prefab, "PickupItem_A", new Vector3(1.8f, 0.2f, 1.6f));
            PlaceItem(prefab, "PickupItem_B", new Vector3(-1.4f, 0.2f, 2.2f));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void PlaceItem(GameObject prefab, string name, Vector3 position)
        {
            if (GameObject.Find(name) != null)
                return;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.position = position;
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
