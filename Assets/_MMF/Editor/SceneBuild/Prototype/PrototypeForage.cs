using MMF.Combat;
using MMF.Core;
using MMF.Truck;
using MMF.Cooking;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeForage
    {
        internal static void CreateAnimals(Sprite sprite, TruckArea truck, Transform player, MapBounds map, WorldZones zones)
        {
            EnsureFolder(Root + "/Data/Monsters");
            var definition = LoadAnimal();
            var tuning = LoadOrCreateTuning<ForageTuning>("ForageTuning");
            var spawner = new GameObject("Animal Spawner").AddComponent<AnimalSpawner>();
            var root = new GameObject("Animal Template");
            root.SetActive(false);
            root.transform.SetParent(spawner.transform, false);
            BuildObjects.CreateUprightVisual(root.transform, "Visual", sprite, definition.Color);
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var monster = root.AddComponent<Monster>();
            SetReference(monster, "_definition", definition);
            root.AddComponent<MonsterSkillTarget>();
            var drops = root.AddComponent<MonsterDrops>();
            SetReference(drops, "_dropTable", LoadAnimalDrops());
            SetReference(drops, "_sprite", sprite);
            SetReference(drops, "_shadowSprite", AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
            SetReference(drops, "_tuning", LoadOrCreateTuning<BackpackTuning>("BackpackTuning"));

            var wander = root.AddComponent<CustomerWander>();
            SetReference(wander, "_tuning", LoadOrCreateTuning<CustomerTuning>("CustomerTuning"));
            SetReference(wander, "_definition", definition);
            SetReference(wander, "_map", map);
            SetReference(wander, "_truck", truck);
            var roaming = root.AddComponent<AnimalRoaming>();
            SetReference(roaming, "_tuning", tuning);
            SetReference(roaming, "_definition", definition);
            SetReference(roaming, "_map", map);
            SetReference(roaming, "_truck", truck);
            SetReference(roaming, "_player", player);
            SetReference(spawner, "_tuning", tuning);
            SetReference(spawner, "_template", monster);
            SetReference(spawner, "_zones", zones);
            SetReference(spawner, "_player", player);
            SetReference(spawner, "_definition", definition);
        }

        private static MonsterDefinition LoadAnimal()
        {
            string path = Root + "/Data/Monsters/Animal.asset";
            var animal = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(path);
            if (animal != null) return animal;
            animal = ScriptableObject.CreateInstance<MonsterDefinition>();
            var data = new SerializedObject(animal);
            data.FindProperty("_size").floatValue = 0.7f;
            data.FindProperty("_health").intValue = 36;
            data.FindProperty("_speed").floatValue = 1.2f;
            data.FindProperty("_color").colorValue = new Color(0.95f, 0.95f, 0.9f);
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(animal, path);
            return animal;
        }

        private static DropTable LoadAnimalDrops()
        {
            string path = Root + "/Data/Monsters/AnimalDrops.asset";
            var table = AssetDatabase.LoadAssetAtPath<DropTable>(path);
            if (table != null) return table;
            var meat = PrototypeItems.LoadItem("MonsterMeat", "怪肉", new Color(0.85f, 0.2f, 0.2f));
            table = ScriptableObject.CreateInstance<DropTable>();
            var data = new SerializedObject(table);
            var entries = data.FindProperty("_entries");
            entries.arraySize = 2;
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_item").objectReferenceValue = meat;
                entry.FindPropertyRelative("_chance").floatValue = 1f;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(table, path);
            return table;
        }

        internal static void CreateMushrooms(Sprite sprite, TruckArea truck, WorldZones zones, ForestTrees trees)
        {
            var tuning = LoadOrCreateTuning<ForageTuning>("ForageTuning");
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            EnsureFolder(Root + "/Data/Items");
            ItemDefinition mushroom = PrototypeItems.LoadItem("Mushroom", "蘑菇", new Color(0.85f, 0.75f, 0.55f));
            var patches = new GameObject("Mushroom Patches").AddComponent<MushroomPatches>();
            var root = new GameObject("Mushroom Template");
            root.SetActive(false);
            root.transform.SetParent(patches.transform, false);
            var spot = root.AddComponent<MushroomSpot>();
            SetReference(spot, "_truck", truck);
            SetReference(spot, "_mushroom", mushroom);
            SetReference(spot, "_sprite", sprite);
            SetReference(spot, "_circle", circle);
            SetReference(spot, "_tuning", tuning);
            SetReference(patches, "_template", spot);
            SetReference(patches, "_tuning", tuning);
            SetReference(patches, "_truck", truck);
            SetReference(patches, "_zones", zones);
            SetReference(patches, "_trees", trees);
        }
    }
}
