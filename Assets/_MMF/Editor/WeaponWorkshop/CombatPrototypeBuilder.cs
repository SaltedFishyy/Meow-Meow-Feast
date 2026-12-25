using System;
using System.IO;
using System.Linq;
using MMF.Combat;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Configures only the combat copy. Never rebuilds the main scene or changes build settings.</summary>
    public static class CombatPrototypeBuilder
    {
        private const string Original = "Assets/_MMF/Scenes/Prototype.unity";
        private const string Copy = "Assets/_MMF/Scenes/Combat Prototype.unity";

        /// <summary>Creates the copy if missing and installs the enemy templates once.</summary>
        [MenuItem("MMF/Build Combat Prototype")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出 Play。");
            if (!File.Exists(Copy) && !AssetDatabase.CopyAsset(Original, Copy))
                throw new IOException("无法创建 " + Copy);
            var scene = SceneManager.GetSceneByPath(Copy);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Copy, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("请先保存 Combat Prototype 中的手动修改。");
                Configure(scene);
            }
            finally
            {
                if (opened && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Configure(Scene scene)
        {
            if (scene.path != Copy) throw new InvalidOperationException(scene.path);
            var roots = scene.GetRootGameObjects();
            var spawner = roots.SelectMany(go => go.GetComponentsInChildren<MonsterSpawner>()).Single();
            spawner.enabled = true;
            if (spawner.TryGetComponent<ZombieWaves>(out var waves)) UnityEngine.Object.DestroyImmediate(waves);
            foreach (var notice in roots.SelectMany(go => go.GetComponentsInChildren<MMF.UI.WaveNotice>(true)))
                UnityEngine.Object.DestroyImmediate(notice.gameObject);
            if (spawner.TryGetComponent<EnemyEncounter>(out _)) return;
            var truck = roots.SelectMany(go => go.GetComponentsInChildren<TruckArea>()).Single();
            var players = roots.SelectMany(go => go.GetComponentsInChildren<PlayerHealth>()).ToArray();
            using var original = new SerializedObject(spawner);
            var originals = original.FindProperty("_monsters");
            if (players.Length == 0 || originals.arraySize == 0 || original.FindProperty("_spawnPoints").arraySize < 5)
                throw new InvalidOperationException("战斗副本缺少玩家、团子模板或原型出生点。");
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
            if (!EditorSceneManager.SaveScene(scene, Copy)) throw new IOException("无法保存 " + Copy);
            Debug.Log("Combat Prototype 已配置。敌人数量在下次 Play 时读取。");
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
