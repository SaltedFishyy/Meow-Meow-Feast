using MMF.Core;
using MMF.Combat;
using MMF.Player;
using MMF.Data;
using MMF.Run;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeMonsters
    {
        internal static RescueGoal CreateMonsters(Sprite sprite, TruckArea truck, PlayerBackpack player, MapBounds arena)
        {
            EnsureFolder(Root + "/Data/Monsters");
            string path = Root + "/Data/Monsters/CursedDumpling.asset";
            MonsterDefinition definition = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<MonsterDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }
            DropTable drops = LoadMonsterDrops();
            BackpackTuning backpackTuning = LoadOrCreateTuning<BackpackTuning>("BackpackTuning");
            MonsterSpawner spawner = new GameObject("Monster Spawner").AddComponent<MonsterSpawner>();
            SetReference(spawner, "_definition", definition);
            SerializedObject truckData = new SerializedObject(truck);
            SerializedProperty doors = truckData.FindProperty("_doorBlockers");
            doors.arraySize = 2;
            SerializedObject spawnData = new SerializedObject(spawner);
            SerializedProperty blockers = spawnData.FindProperty("_doorBlockers");
            blockers.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                BoxCollider2D door = CreateWall("Monster Door Blocker " + i, truck.transform);
                doors.GetArrayElementAtIndex(i).objectReferenceValue = door.transform;
                blockers.GetArrayElementAtIndex(i).objectReferenceValue = door;
            }
            truckData.ApplyModifiedPropertiesWithoutUndo();
            truck.RefreshLayout();
            Collider2D[] playerColliders = player.GetComponentsInChildren<Collider2D>();
            SerializedProperty players = spawnData.FindProperty("_playerColliders");
            players.arraySize = playerColliders.Length;
            for (int i = 0; i < playerColliders.Length; i++)
                players.GetArrayElementAtIndex(i).objectReferenceValue = playerColliders[i];
            TruckHealth truckHealth = truck.GetComponent<TruckHealth>();
            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            Collider2D playerCollider = player.GetComponent<Collider2D>();
            Vector2[] positions = { new Vector2(0f, 7f), new Vector2(-13f, 5f),
                new Vector2(13f, 2f), new Vector2(-10f, -5f), new Vector2(9f, -5.5f) };
            SerializedProperty points = spawnData.FindProperty("_spawnPoints");
            SerializedProperty monsters = spawnData.FindProperty("_monsters");
            points.arraySize = monsters.arraySize = positions.Length;
            for (int i = 0; i < positions.Length; i++)
            {
                Transform point = new GameObject("Monster Spawn " + i).transform;
                point.SetParent(spawner.transform, false);
                point.position = truck.transform.position + (Vector3)positions[i];
                Monster monster = CreateMonster("Cursed Dumpling " + i, sprite, definition, point.position,
                    truck, arena, truckHealth, playerHealth, playerCollider);
                MonsterDrops dropsComponent = monster.gameObject.AddComponent<MonsterDrops>();
                SetReference(dropsComponent, "_dropTable", drops);
                SetReference(dropsComponent, "_tuning", backpackTuning);
                SetReference(dropsComponent, "_sprite", sprite);
                SetReference(dropsComponent, "_shadowSprite", AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
                SerializedObject dropsData = new SerializedObject(dropsComponent);
                dropsData.FindProperty("_size").floatValue = 0.4f;
                dropsData.ApplyModifiedPropertiesWithoutUndo();
                points.GetArrayElementAtIndex(i).objectReferenceValue = point;
                monsters.GetArrayElementAtIndex(i).objectReferenceValue = monster;
            }
            spawnData.ApplyModifiedPropertiesWithoutUndo();
            RescueGoal goal = CreateCustomers(sprite, truck, arena, truckHealth, playerHealth, playerCollider);
            AssetDatabase.SaveAssets();
            return goal;
        }

        private static RescueGoal CreateCustomers(Sprite sprite, TruckArea truck, MapBounds arena,
            TruckHealth truckHealth, PlayerHealth playerHealth, Collider2D playerCollider)
        {
            string path = Root + "/Data/Monsters/Customer.asset";
            MonsterDefinition definition = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<MonsterDefinition>();
                SerializedObject data = new SerializedObject(definition);
                data.FindProperty("_color").colorValue = new Color(1f, 0.45f, 0.75f);
                data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(definition, path);
            }

            CustomerSpawner spawner = new GameObject("Customer Spawner").AddComponent<CustomerSpawner>();
            Monster template = CreateMonster("Customer Template", sprite, definition, truck.transform.position,
                truck, arena, truckHealth, playerHealth, playerCollider);
            template.gameObject.SetActive(false);
            template.transform.SetParent(spawner.transform, true);
            Customer customer = template.gameObject.AddComponent<Customer>();

            Canvas icon = new GameObject("Hunger Icon", typeof(RectTransform)).AddComponent<Canvas>();
            icon.renderMode = RenderMode.WorldSpace;
            icon.sortingOrder = 3;
            RectTransform iconRect = (RectTransform)icon.transform;
            iconRect.SetParent(template.GetComponentInChildren<SpriteRenderer>(true).transform.parent, false);
            iconRect.localPosition = new Vector3(0f, 0.72f, 0f);
            iconRect.localScale = Vector3.one * 0.01f;
            iconRect.sizeDelta = new Vector2(40f, 40f);
            Text label = PrototypeHud.UiText("Hunger Label", iconRect, iconRect.sizeDelta, Vector2.zero, 32);
            label.text = "饿";
            if (!label.font.HasCharacter('饿'))
            {
                label.enabled = false;
                SpriteRenderer square = CreateSprite("Hunger Square", sprite, Color.white, 3);
                square.transform.SetParent(iconRect.parent, false);
                square.transform.localPosition = iconRect.localPosition;
                square.transform.localScale = Vector3.one * 0.25f;
            }

            CustomerTuning tuning = LoadOrCreateTuning<CustomerTuning>("CustomerTuning");

            SetReference(customer, "_tuning", tuning);
            SetReference(customer, "_definition", definition);
            SetReference(spawner, "_tuning", tuning);
            SetReference(spawner, "_template", customer);
            SerializedObject spawnData = new SerializedObject(spawner);
            SerializedProperty points = spawnData.FindProperty("_spawnPoints");
            Vector2[] offsets = { new Vector2(-6f, -7.5f), new Vector2(6f, -7.5f) };
            points.arraySize = offsets.Length;
            for (int i = 0; i < offsets.Length; i++)
            {
                Transform point = new GameObject("Customer Spawn " + i).transform;
                point.SetParent(spawner.transform, false);
                point.position = truck.transform.position + (Vector3)offsets[i];
                points.GetArrayElementAtIndex(i).objectReferenceValue = point;
            }
            spawnData.ApplyModifiedPropertiesWithoutUndo();
            RescueGoal goal = spawner.gameObject.AddComponent<RescueGoal>();
            SetReference(goal, "_spawner", spawner);
            SetReference(goal, "_tuning", LoadOrCreateTuning<MissionTuning>("MissionTuning"));
            return goal;
        }

        private static Monster CreateMonster(string name, Sprite sprite, MonsterDefinition definition,
            Vector3 position, TruckArea truck, MapBounds arena, TruckHealth truckHealth,
            PlayerHealth playerHealth, Collider2D playerCollider)
        {
            GameObject root = new GameObject(name);
            root.transform.position = position;
            root.transform.localScale = Vector3.one * definition.Size;
            CreateUprightVisual(root.transform, "Visual", sprite, definition.Color);
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            root.AddComponent<BoxCollider2D>();
            MonsterTargeting targeting = root.AddComponent<MonsterTargeting>();
            SetReference(targeting, "_definition", definition);
            SetReference(targeting, "_player", playerHealth.transform);
            SetReference(targeting, "_playerHealth", playerHealth);
            SetReference(targeting, "_truck", truck);
            Monster monster = root.AddComponent<Monster>();
            SetReference(monster, "_definition", definition);
            MonsterAttack attack = root.AddComponent<MonsterAttack>();
            SetReference(attack, "_definition", definition);
            SetReference(attack, "_player", playerHealth);
            SetReference(attack, "_playerCollider", playerCollider);
            SetReference(attack, "_truck", truck);
            SetReference(attack, "_truckHealth", truckHealth);
            MonsterTruckRoutine truckRoutine = root.AddComponent<MonsterTruckRoutine>();
            SetReference(truckRoutine, "_definition", definition);
            SetReference(truckRoutine, "_truck", truck);
            SetReference(truckRoutine, "_map", arena);
            SetReference(targeting, "_truckRoutine", truckRoutine);
            SetReference(attack, "_truckRoutine", truckRoutine);
            return monster;
        }

        private static DropTable LoadMonsterDrops()
        {
            EnsureFolder(Root + "/Data/Items");
            ItemDefinition meat = PrototypeItems.LoadItem("MonsterMeat", "怪肉", new Color(0.85f, 0.2f, 0.2f));
            ItemDefinition arm = LoadMonsterPart("MonsterArm", "怪物手臂", new Color(0.75f, 0.35f, 0.55f));
            ItemDefinition leg = LoadMonsterPart("MonsterLeg", "怪物腿", new Color(0.8f, 0.5f, 0.25f));
            string path = Root + "/Data/Monsters/CursedDumplingDrops.asset";
            DropTable table = AssetDatabase.LoadAssetAtPath<DropTable>(path);
            if (table != null) return table;
            table = ScriptableObject.CreateInstance<DropTable>();
            SerializedObject data = new SerializedObject(table);
            SerializedProperty entries = data.FindProperty("_entries");
            ItemDefinition[] items = { meat, arm, leg };
            float[] chances = { 0.6f, 0.3f, 0.3f };
            entries.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_item").objectReferenceValue = items[i];
                entry.FindPropertyRelative("_chance").floatValue = chances[i];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(table, path);
            return table;
        }

        private static ItemDefinition LoadMonsterPart(string id, string displayName, Color color)
        {
            Color friedColor = color * new Color(0.65f, 0.65f, 0.65f, 1f);
            ItemDefinition fried = PrototypeItems.LoadItem("Fried" + id, "煎" + displayName, friedColor, feedsCustomer: true);
            ConfigureMonsterPart(fried, "Fried" + id, "煎" + displayName, friedColor, null);
            ItemDefinition raw = PrototypeItems.LoadItem(id, displayName, color);
            ConfigureMonsterPart(raw, id, displayName, color, fried);
            return raw;
        }

        private static void ConfigureMonsterPart(ItemDefinition item, string id, string displayName,
            Color color, ItemDefinition fryingResult)
        {
            SerializedObject data = new SerializedObject(item);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_displayName").stringValue = displayName;
            data.FindProperty("_color").colorValue = color;
            data.FindProperty("_fryingResult").objectReferenceValue = fryingResult;
            data.FindProperty("_neverExpiresOnGround").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
