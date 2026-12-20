using System;
using System.IO;
using System.Linq;
using MMF.Combat;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using MMF.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Configures only Game Loop Sandbox. Never rebuilds the main scene or changes build settings.</summary>
    public static class CombatPrototypeBuilder
    {
        private const string Original = "Assets/_MMF/Scenes/Prototype.unity";
        private const string Legacy = "Assets/_MMF/Scenes/Combat Prototype.unity";
        internal const string ScenePath = "Assets/_MMF/Scenes/Game Loop Sandbox.unity";

        /// <summary>Migrates the existing sandbox in place and installs the enemy templates once.</summary>
        [MenuItem("MMF/Build Game Loop Sandbox")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出 Play。");
            if (File.Exists(Legacy))
            {
                var legacy = SceneManager.GetSceneByPath(Legacy);
                if (legacy.isLoaded && legacy.isDirty) throw new InvalidOperationException("请先保存沙盒场景中的手动修改。");
                if (File.Exists(ScenePath)) throw new IOException("新旧沙盒场景同时存在，已停止以免覆盖。");
                string error = AssetDatabase.MoveAsset(Legacy, ScenePath);
                if (!string.IsNullOrEmpty(error)) throw new IOException(error);
            }
            if (!File.Exists(ScenePath) && !AssetDatabase.CopyAsset(Original, ScenePath))
                throw new IOException("无法创建 " + ScenePath);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("请先保存 Game Loop Sandbox 中的手动修改。");
                Configure(scene);
                if (scene.isDirty && !EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("无法保存 " + ScenePath);
                Debug.Log("Game Loop Sandbox 已配置。敌人数量在下次 Play 时读取。");
            }
            finally
            {
                if (opened && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Configure(Scene scene)
        {
            if (scene.path != ScenePath) throw new InvalidOperationException(scene.path);
            var roots = scene.GetRootGameObjects();
            var spawner = roots.SelectMany(go => go.GetComponentsInChildren<MonsterSpawner>()).Single();
            var truck = roots.SelectMany(go => go.GetComponentsInChildren<TruckArea>()).Single();
            RemoveSettlement(scene, roots);
            using var health = new SerializedObject(truck.GetComponent<TruckHealth>());
            var refill = health.FindProperty("_sandboxRefill");
            if (!refill.boolValue)
            {
                refill.boolValue = true;
                health.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
            }
            if (spawner.TryGetComponent<EnemyEncounter>(out _)) return;
            var players = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PlayerHealth>()).ToArray();
            using var original = new SerializedObject(spawner);
            var originals = original.FindProperty("_monsters");
            if (players.Length == 0 || originals.arraySize == 0 || original.FindProperty("_spawnPoints").arraySize < 5)
                throw new InvalidOperationException("沙盒缺少玩家、团子模板或原型出生点。");
            var source = (Monster)originals.GetArrayElementAtIndex(0).objectReferenceValue;
            var definitions = EnemyPresets.Ensure();
            var roster = spawner.gameObject.AddComponent<EnemyEncounter>();
            var templates = new Monster[definitions.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                var data = definitions[i];
                var template = UnityEngine.Object.Instantiate(source, spawner.transform);
                template.gameObject.SetActive(false);
                template.name = data.name + " Template";
                // The old attack is retained on the inactive originals and all customers.
                UnityEngine.Object.DestroyImmediate(template.GetComponent<MonsterAttack>());
                Link(template, "_definition", data);
                Link(template.GetComponent<MonsterTargeting>(), "_definition", data);
                Link(template.GetComponent<MonsterTruckRoutine>(), "_definition", data);
                Link(template.GetComponent<MonsterDrops>(), "_dropTable", data.Drops);
                template.gameObject.AddComponent<EnemyTelegraph>();
                Link(template.gameObject.AddComponent<EnemyBrain>(), "_world", roster);
                templates[i] = template;
            }
            Link(roster, "_templates", templates);
            Link(roster, "_players", players);
            Link(roster, "_truck", truck);
            Link(roster, "_health", truck.GetComponent<TruckHealth>());
            for (int i = 0; i < originals.arraySize; i++)
                ((Monster)originals.GetArrayElementAtIndex(i).objectReferenceValue).gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void RemoveSettlement(Scene scene, GameObject[] roots)
        {
            // A fresh Prototype copy includes route selection, camp upgrades and currency settlement.
            // The original combat scene only has a purification target and a game-over overlay.
            void Remove(UnityEngine.Object target)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                UnityEngine.Object.DestroyImmediate(target);
            }

            void RemoveOverlay(Component owner)
            {
                using var obj = new SerializedObject(owner);
                var overlay = obj.FindProperty("_overlay").objectReferenceValue as GameObject;
                if (overlay != null && overlay != owner.gameObject && overlay.transform.IsChildOf(owner.transform))
                    Remove(overlay);
                Remove(owner);
            }

            foreach (var root in roots)
            {
                if (root.TryGetComponent<MMF.Run.RunController>(out _))
                {
                    Remove(root);
                    continue;
                }
                foreach (var screen in root.GetComponentsInChildren<GameOverScreen>(true)) RemoveOverlay(screen);
                foreach (var view in root.GetComponentsInChildren<RouteMapView>(true)) RemoveOverlay(view);
                foreach (var progress in root.GetComponentsInChildren<PurifyProgressLabel>(true)) Remove(progress.gameObject);
                foreach (var goal in root.GetComponentsInChildren<PurifyGoal>(true)) Remove(goal);
            }
        }

        private static void Link(Component owner, string field, params UnityEngine.Object[] values)
        {
            using var obj = new SerializedObject(owner);
            var property = obj.FindProperty(field);
            if (property.isArray)
            {
                property.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            else property.objectReferenceValue = values[0];
            obj.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
