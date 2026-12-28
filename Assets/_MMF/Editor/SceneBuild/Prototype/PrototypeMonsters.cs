using MMF.Core;
using MMF.Combat;
using MMF.Player;
using MMF.Data;
using MMF.Run;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using MMF.UI;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeMonsters
    {
        internal static RescueGoal CreateMonsters(Sprite sprite, TruckArea truck, PlayerBackpack player, MapBounds arena,
            WorldZones zones, Transform camera, out ZombieWaves waves)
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
            spawner.enabled = false;
            SetReference(spawner, "_definition", definition);
            waves = spawner.gameObject.AddComponent<ZombieWaves>();
            SetReference(waves, "_tuning", LoadOrCreateTuning<WaveTuning>("WaveTuning"));
            SetReference(waves, "_map", arena);
            SetReference(waves, "_truck", truck);
            SetReference(waves, "_view", camera.GetComponent<Camera>());
            SetReference(waves, "_player", player.transform);
            SetReference(waves, "_definition", definition);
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
            TurnedZombies zombies = spawner.gameObject.AddComponent<TurnedZombies>();
            SetReference(zombies, "_truck", truck);
            SetReference(zombies, "_player", playerCollider);
            var zombieData = new SerializedObject(zombies);
            SerializedProperty zombieDoors = zombieData.FindProperty("_doorBlockers");
            zombieDoors.arraySize = blockers.arraySize;
            for (int i = 0; i < blockers.arraySize; i++)
                zombieDoors.GetArrayElementAtIndex(i).objectReferenceValue = blockers.GetArrayElementAtIndex(i).objectReferenceValue;
            zombieData.ApplyModifiedPropertiesWithoutUndo();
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
                if (i == 0)
                {
                    Monster zombie = Object.Instantiate(monster, spawner.transform);
                    zombie.name = "Turned Zombie Template";
                    Object.DestroyImmediate(zombie.GetComponent<MonsterDrops>());
                    zombie.gameObject.SetActive(false);
                    CreateBinding(zombie, camera);
                    SetReference(zombies, "_template", zombie);
                    SetReference(waves, "_template", zombie);
                }
                monster.gameObject.SetActive(false);
                points.GetArrayElementAtIndex(i).objectReferenceValue = point;
                monsters.GetArrayElementAtIndex(i).objectReferenceValue = monster;
            }
            spawnData.ApplyModifiedPropertiesWithoutUndo();
            RescueGoal goal = CreateCustomers(sprite, truck, arena, zones, truckHealth, playerHealth, playerCollider, zombies);
            AssetDatabase.SaveAssets();
            return goal;
        }

        private static void CreateBinding(Monster zombie, Transform camera)
        {
            var binding = zombie.gameObject.AddComponent<BoundZombie>();
            SetReference(binding, "_tuning", LoadOrCreateTuning<DiningTuning>("DiningTuning"));
            var prompt = new GameObject("Break Free Prompt").AddComponent<TextMesh>();
            prompt.transform.SetParent(zombie.transform, false);
            prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var renderer = prompt.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = prompt.font.material;
            renderer.sortingOrder = 11;
            prompt.anchor = TextAnchor.MiddleCenter;
            prompt.alignment = TextAlignment.Center;
            prompt.fontSize = 64;
            prompt.characterSize = 0.1f;
            prompt.color = new Color(1f, 0.48f, 0.05f);
            prompt.text = "挣脱绳子！";
            prompt.gameObject.SetActive(false);
            var view = zombie.gameObject.AddComponent<BoundZombieView>();
            SetReference(view, "_binding", binding);
            SetReference(view, "_visual", zombie.GetComponentInChildren<UprightVisual>(true).Body.transform);
            SetReference(view, "_camera", camera);
            SetReference(view, "_prompt", prompt);
        }

        private static RescueGoal CreateCustomers(Sprite sprite, TruckArea truck, MapBounds arena, WorldZones zones,
            TruckHealth truckHealth, PlayerHealth playerHealth, Collider2D playerCollider, TurnedZombies zombies)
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
                truck, arena, truckHealth, playerHealth, playerCollider, customer: true);
            template.gameObject.SetActive(false);
            template.transform.SetParent(spawner.transform, true);
            Customer customer = template.gameObject.AddComponent<Customer>();

            Transform barRoot = new GameObject("Condition Bar").transform;
            barRoot.SetParent(template.GetComponentInChildren<SpriteRenderer>(true).transform.parent, false);
            // Toward the camera, so the truck wall behind a seat cannot hide the bar.
            barRoot.localPosition = new Vector3(0f, 1.27f, -3f);
            SpriteRenderer fill = CreateSprite("Fill", sprite, Color.white, 3);
            fill.transform.SetParent(barRoot, false);
            CustomerConditionBar bar = barRoot.gameObject.AddComponent<CustomerConditionBar>();
            SetReference(bar, "_customer", customer);
            SetReference(bar, "_fill", fill);
            Vector2 size = new SerializedObject(bar).FindProperty("_size").vector2Value;
            SpriteRenderer background = CreateSprite("Background", sprite, new Color(0.12f, 0.1f, 0.15f), 2);
            background.transform.SetParent(barRoot, false);
            background.transform.localScale = new Vector3(size.x, size.y, 1f);

            CustomerTuning tuning = LoadOrCreateTuning<CustomerTuning>("CustomerTuning");

            CustomerStun stun = template.gameObject.AddComponent<CustomerStun>();
            SetReference(stun, "_tuning", tuning);
            CustomerStunView view = template.gameObject.AddComponent<CustomerStunView>();
            SetReference(view, "_visualTuning", LoadOrCreateTuning<VisualTuning>("VisualTuning"));
            SetReference(view, "_visual", template.GetComponentInChildren<SpriteRenderer>(true));
            SetReference(view, "_bar", barRoot);
            CustomerWander wander = template.gameObject.AddComponent<CustomerWander>();
            var scent = template.gameObject.AddComponent<CustomerScent>();
            SetReference(scent, "_source", truck.GetComponent<TruckScent>());
            SetReference(scent, "_map", arena);
            SetReference(wander, "_tuning", tuning);
            SetReference(wander, "_map", arena);
            SetReference(wander, "_truck", truck);
            SetReference(wander, "_definition", definition);
            SetReference(customer, "_tuning", tuning);
            SetReference(spawner, "_tuning", tuning);
            SetReference(spawner, "_world", LoadOrCreateTuning<CustomerWorldTuning>("CustomerWorldTuning"));
            SetReference(spawner, "_zones", zones);
            PrototypeSpecies.Assign(spawner);
            PrototypeClues.Attach(spawner, customer, tuning, barRoot, size);
            SetReference(spawner, "_template", customer);
            SetReference(spawner, "_zombies", zombies);
            RescueGoal goal = spawner.gameObject.AddComponent<RescueGoal>();
            SetReference(goal, "_spawner", spawner);
            SetReference(goal, "_tuning", LoadOrCreateTuning<MissionTuning>("MissionTuning"));
            return goal;
        }

        private static Monster CreateMonster(string name, Sprite sprite, MonsterDefinition definition,
            Vector3 position, TruckArea truck, MapBounds arena, TruckHealth truckHealth,
            PlayerHealth playerHealth, Collider2D playerCollider, bool customer = false)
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
            if (customer) return monster;
            MonsterTruckRoutine truckRoutine = root.AddComponent<MonsterTruckRoutine>();
            SetReference(truckRoutine, "_definition", definition);
            SetReference(truckRoutine, "_truck", truck);
            SetReference(truckRoutine, "_map", arena);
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
            ItemDefinition fried = PrototypeItems.LoadItem("Fried" + id, "煎" + displayName, friedColor, PrototypeDishes.FriedMeat());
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
