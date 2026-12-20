using System;
using System.IO;
using System.Linq;
using MMF.Combat;
using MMF.Cooking;
using MMF.Core;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using MMF.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Installs harvest sites and M1 loot overrides only in Game Loop Sandbox.</summary>
    public static class HarvestPrototypeBuilder
    {
        private const string ScenePath = CombatPrototypeBuilder.ScenePath;

        [MenuItem("MMF/Build M1 Food")]
        public static void Build()
        {
            CombatPrototypeBuilder.Build();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (scene.path != ScenePath || scene.isDirty)
                    throw new InvalidOperationException("请先保存 Game Loop Sandbox。");
                Configure(scene);
                if (scene.isDirty && !EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("无法保存 " + ScenePath);
                Debug.Log("M1 已接入 Game Loop Sandbox。请在 MMF → 数值中编辑 M1Ingredients 和 M1 开头的掉落表。");
            }
            finally
            {
                if (opened && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Configure(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            T Find<T>() where T : Component =>
                roots.SelectMany(root => root.GetComponentsInChildren<T>()).Single();

            var map = Find<MapBounds>();
            var player = Find<PlayerInputReader>();
            var hud = Find<TruckHealthBar>().GetComponentInParent<Canvas>();
            var truck = Find<TruckArea>();
            var roster = Find<EnemyEncounter>();
            var points = References(Find<MonsterSpawner>(), "_spawnPoints")
                .Concat(References(Find<CustomerSpawner>(), "_spawnPoints")).ToArray();
            var tuning = IngredientAssets.Ensure();
            var ground = IngredientAssets.Required<BackpackTuning>("Tuning/BackpackTuning");
            var square = Placeholder("WhiteSquare");
            var circle = Placeholder("WhiteCircle");

            foreach (Monster monster in References(roster, "_templates"))
            {
                using var data = new SerializedObject(monster);
                var enemy = data.FindProperty("_definition").objectReferenceValue;
                if (enemy.name != "Intern" && enemy.name != "OfficeWorker" && enemy.name != "MiddleManager")
                    continue;
                var table = IngredientAssets.Required<DropTable>("Monsters/M1" + enemy.name + "Drops");
                Bind(monster.GetComponent<MonsterDrops>(), "_dropTable", table);
            }

            var field = Ensure<HarvestField>(map.gameObject);
            Bind(field, "_tuning", tuning);
            Bind(field, "_map", map);
            Bind(field, "_truck", truck);
            Bind(field, "_ground", ground);
            Bind(field, "_square", square);
            Bind(field, "_circle", circle);
            using (var data = new SerializedObject(field))
            {
                var anchors = data.FindProperty("_spawnPoints");
                anchors.arraySize = points.Length;
                for (int i = 0; i < points.Length; i++)
                    anchors.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            var harvest = Ensure<PlayerHarvest>(player.gameObject);
            Bind(harvest, "_field", field);
            Bind(Ensure<HarvestPrompt>(hud.gameObject), "_player", harvest);
        }

        private static Sprite Placeholder(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MMF/Art/Placeholder/" + name + ".png");
            if (sprite == null) throw new InvalidOperationException("缺少占位图 " + name);
            return sprite;
        }

        private static Object[] References(Component owner, string field)
        {
            using var data = new SerializedObject(owner);
            var array = data.FindProperty(field);
            var result = new Object[array.arraySize];
            for (int i = 0; i < result.Length; i++)
                result[i] = array.GetArrayElementAtIndex(i).objectReferenceValue;
            return result;
        }

        private static T Ensure<T>(GameObject owner) where T : Component =>
            owner.TryGetComponent<T>(out var component) ? component : owner.AddComponent<T>();

        private static void Bind(Component owner, string field, Object value)
        {
            using var data = new SerializedObject(owner);
            var property = data.FindProperty(field);
            if (property.objectReferenceValue == value) return;
            property.objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(owner.gameObject.scene);
        }
    }
}
