using System.IO;
using MMF.Core;
using MMF.Combat;
using MMF.Player;
using MMF.Data;
using MMF.Run;
using MMF.Truck;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    /// <summary>Builds the map, truck, follow camera and backpack prototype from source assets.</summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = Root + "/Scenes/Prototype.unity";

        /// <summary>Rebuilds, saves and opens the prototype scene; safe to invoke repeatedly.</summary>
        [MenuItem("MMF/Build Prototype Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("Stop Play mode before building the prototype scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(Root + "/Scenes");
            EnsureFolder(Root + "/Art/Placeholder");
            // Load assets after replacing the scene so scene unloading cannot invalidate them.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Sprite sprite = LoadPlaceholder(SpritePath);
            LoadPlaceholder(CirclePath);
            ConfigureTransparencySorting();
            InputActionAsset controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (controls == null || controls.FindAction("Gameplay/Move") == null)
            {
                Debug.LogError("Cannot build prototype: MMFControls/Gameplay/Move is missing.");
                return;
            }
            string[] requiredActions = { "SelectSlot1", "SelectSlot2", "SelectSlot3", "SelectSlot4", "SelectSlot5", "SelectSlot6", "SelectSlot7", "SelectSlot8", "SelectSlot9", "ScrollSlot", "Drop", "PlaceInPan", "Lift", "Throw", "Restart" };
            foreach (string action in requiredActions)
                if (controls.FindAction("Gameplay/" + action) == null)
                {
                    Debug.LogError("Cannot build prototype: missing Gameplay/" + action);
                    return;
                }
            if (sprite == null)
            {
                Debug.LogError("Cannot build prototype: placeholder sprite is missing.");
                return;
            }

            CameraTuning cameraTuning = LoadOrCreateTuning<CameraTuning>("CameraTuning");
            WorldTuning world = LoadOrCreateTuning<WorldTuning>("WorldTuning");
            Camera camera = PrototypePlayer.CreateCamera(cameraTuning);
            Light2D light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            light.intensity = 1f;

            SpriteRenderer ground = CreateSprite("Ground", sprite,
                new Color(0.22f, 0.32f, 0.29f), -1);
            GameObject bounds = new GameObject("Bounds");
            BoxCollider2D left = CreateWall("Left", bounds.transform);
            BoxCollider2D right = CreateWall("Right", bounds.transform);
            BoxCollider2D top = CreateWall("Top", bounds.transform);
            BoxCollider2D bottom = CreateWall("Bottom", bounds.transform);

            MapBounds arena = bounds.AddComponent<MapBounds>();
            SerializedObject arenaData = new SerializedObject(arena);
            arenaData.FindProperty("_tuning").objectReferenceValue = LoadOrCreateTuning<MapTuning>("MapTuning");
            arenaData.FindProperty("_world").objectReferenceValue = world;
            arenaData.FindProperty("_camera").objectReferenceValue = camera;
            arenaData.FindProperty("_ground").objectReferenceValue = ground.transform;
            arenaData.FindProperty("_left").objectReferenceValue = left;
            arenaData.FindProperty("_right").objectReferenceValue = right;
            arenaData.FindProperty("_top").objectReferenceValue = top;
            arenaData.FindProperty("_bottom").objectReferenceValue = bottom;
            arenaData.ApplyModifiedPropertiesWithoutUndo();


            PlayerBackpack backpack = PrototypePlayer.CreatePlayer(sprite, controls);
            TruckArea truck = CreateTruck(sprite);
            var riders = truck.gameObject.AddComponent<TruckRiders>();
            SetReference(riders, "_player", backpack.GetComponent<Rigidbody2D>());
            var push = truck.gameObject.AddComponent<TruckPush>();
            SetReference(push, "_player", backpack.GetComponent<Rigidbody2D>());
            var drive = truck.gameObject.AddComponent<TruckDrive>();
            SetReference(drive, "_map", arena);
            var (zones, trees) = PrototypeWorld.Attach(arena, ground, truck, drive, backpack.GetComponentInChildren<UprightVisual>());
            truck.gameObject.AddComponent<TruckScent>();
            var driveTuning = LoadOrCreateTuning<DriveTuning>("DriveTuning");
            SetReference(drive, "_tuning", driveTuning);
            SetReference(backpack.GetComponent<PlayerDowned>(), "_truck", truck);
            SerializedObject throwData = new SerializedObject(backpack.GetComponent<PlayerThrow>());
            SerializedProperty throwWalls = throwData.FindProperty("_walls");
            SerializedObject truckData = new SerializedObject(truck);
            SerializedProperty truckWalls = truckData.FindProperty("_walls");
            SerializedProperty cab = truckData.FindProperty("_cab");
            BoxCollider2D[] mapWalls = { left, right, top, bottom };
            throwWalls.arraySize = truckWalls.arraySize + mapWalls.Length + cab.arraySize;
            for (int i = 0; i < truckWalls.arraySize; i++)
                throwWalls.GetArrayElementAtIndex(i).objectReferenceValue =
                    ((Transform)truckWalls.GetArrayElementAtIndex(i).objectReferenceValue).GetComponent<BoxCollider2D>();
            for (int i = 0; i < mapWalls.Length; i++)
                throwWalls.GetArrayElementAtIndex(truckWalls.arraySize + i).objectReferenceValue = mapWalls[i];
            for (int i = 0; i < cab.arraySize; i++)
                throwWalls.GetArrayElementAtIndex(truckWalls.arraySize + mapWalls.Length + i).objectReferenceValue =
                    ((Transform)cab.GetArrayElementAtIndex(i).objectReferenceValue).GetComponent<BoxCollider2D>();
            throwData.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject backpackData = new SerializedObject(backpack);
            backpackData.CopyFromSerializedProperty(throwWalls);
            backpackData.ApplyModifiedPropertiesWithoutUndo();
            PlayerAttack attack = backpack.gameObject.AddComponent<PlayerAttack>();
            SetReference(attack, "_truck", truck);
            var workshop = backpack.gameObject.AddComponent<WorkshopWeaponController>();
            SetReference(riders, "_weapon", workshop);
            SetReference(workshop, "_visualTuning", LoadOrCreateTuning<VisualTuning>("VisualTuning"));
            SetReference(workshop, "_shadowSprite", AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
            RescueGoal goal = PrototypeMonsters.CreateMonsters(sprite, truck, backpack, arena, zones, camera.transform, out ZombieWaves waves);
            FollowCamera follow = camera.gameObject.AddComponent<FollowCamera>();
            SetReference(follow, "_tuning", cameraTuning);
            SetReference(follow, "_world", world);
            SetReference(follow, "_target", backpack.transform);
            SetReference(follow, "_map", arena);
            SetReference(follow, "_truck", truck);
            PrototypeForage.CreateMushrooms(sprite, zones, trees);
            PrototypeForage.CreateAnimals(sprite, truck, backpack.transform, arena, zones);
            RectTransform row = PrototypeHud.CreateBackpackContent(sprite, backpack, camera);
            PrototypeHud.CreatePlayerHealthBar(row.parent, backpack.GetComponent<PlayerHealth>());
            PrototypeHud.CreateTruckHealthBar(row.parent, truck.GetComponent<TruckHealth>(), goal, waves);
            Transform frying = PrototypeCooking.CreateFrying(sprite, backpack, truck, row, camera);
            Transform soup = PrototypeSoup.Create(sprite, backpack, row, camera);
            frying.SetParent(truck.transform, true);
            soup.SetParent(truck.transform, true);
            PrototypeScent.Attach(truck, frying, soup, ground, zones);
            TruckSeats seats = PrototypeSeats.Create(sprite, backpack.GetComponent<PlayerCarry>(), truck, camera);
            var layout = truck.gameObject.AddComponent<TruckLayout>();
            SetReference(layout, "_truck", truck);
            SetReference(layout, "_tuning", LoadOrCreateTuning<TruckLayoutTuning>("TruckLayoutTuning"));
            SetReference(layout, "_frying", frying);
            SetReference(layout, "_soup", soup);
            SetReference(layout, "_seats", seats);
            PrototypeDriving.Create(drive, layout, backpack, driveTuning);
            layout.ApplyLayout();
            TruckHealth health = truck.GetComponent<TruckHealth>();
            PlayerInputReader playerInput = backpack.GetComponent<PlayerInputReader>();
            PrototypeRecipes.Create(row.parent, playerInput, health, goal);
            PrototypeHud.CreateGameOverScreen(row.parent, health, playerInput, controls, goal);
            PrototypeIndicators.Create(row, camera, truck.transform);
            SetReference(arena, "_backpackRow", row);
            Canvas.ForceUpdateCanvases();
            arena.RefreshLayout();
            ValidateReferences(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save " + ScenePath);
            RegisterPrototypeScene();
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateReferences(scene);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log("Prototype scene rebuilt: " + ScenePath);
        }

        private static void RegisterPrototypeScene()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path != ScenePath) continue;
                if (!scenes[i].enabled)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes;
                }
                return;
            }

            System.Array.Resize(ref scenes, scenes.Length + 1);
            scenes[scenes.Length - 1] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = scenes;
        }

        private static TruckArea CreateTruck(Sprite sprite)
        {
            TruckArea truck = new GameObject("Truck").AddComponent<TruckArea>();
            TruckHealth health = truck.gameObject.AddComponent<TruckHealth>();
            TruckTuning tuning = LoadOrCreateTuning<TruckTuning>("TruckTuning");
            SetReference(health, "_tuning", tuning);
            SetReference(truck, "_tuning", tuning);
            SpriteRenderer floor = CreateSprite("Truck Floor", sprite, new Color(0.7f, 0.67f, 0.52f), 0);
            floor.transform.SetParent(truck.transform, false);
            SetReference(truck, "_floor", floor.transform);
            SerializedObject data = new SerializedObject(truck);
            SerializedProperty walls = data.FindProperty("_walls");
            walls.arraySize = 6;
            for (int i = 0; i < walls.arraySize; i++)
            {
                BoxCollider2D wall = CreateWall("Truck Wall " + i, truck.transform);
                walls.GetArrayElementAtIndex(i).objectReferenceValue = wall.transform;
            }
            SerializedProperty cab = data.FindProperty("_cab");
            string[] cabParts = { "Cab Upper Side", "Cab Lower Side", "Cab Dashboard" };
            cab.arraySize = cabParts.Length;
            for (int i = 0; i < cabParts.Length; i++)
                cab.GetArrayElementAtIndex(i).objectReferenceValue = CreateWall(cabParts[i], truck.transform).transform;
            data.ApplyModifiedPropertiesWithoutUndo();
            TruckVisual visual = truck.gameObject.AddComponent<TruckVisual>();
            SetReference(visual, "_tuning", tuning);
            SetReference(visual, "_player", Object.FindAnyObjectByType<PlayerBackpack>().transform);
            SetReference(visual, "_shader", AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Art/TruckUnlit.shader"));
            return truck;
        }
        private static void ValidateReferences(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null) throw new System.InvalidOperationException("Missing script under " + root.name);
                if (component.GetType().Namespace == null || !component.GetType().Namespace.StartsWith("MMF.")) continue;
                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                        throw new System.InvalidOperationException(component.name + "/" + component.GetType().Name + ": missing " + property.propertyPath);
            }
        }

        private static void ConfigureTransparencySorting()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Renderer2D.asset");
            var data = new SerializedObject(renderer);
            data.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
            data.FindProperty("m_TransparencySortAxis").vector3Value = Vector3.up;
            if (data.ApplyModifiedPropertiesWithoutUndo())
                AssetDatabase.SaveAssetIfDirty(renderer);
        }
    }
}
