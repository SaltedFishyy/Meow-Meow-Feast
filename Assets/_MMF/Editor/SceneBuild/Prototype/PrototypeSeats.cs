using MMF.Core;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using MMF.UI;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeSeats
    {
        internal static TruckSeats Create(Sprite sprite, PlayerCarry carry, TruckArea truck, Camera camera)
        {
            var seats = truck.gameObject.AddComponent<TruckSeats>();
            SetReference(seats, "_tuning", LoadOrCreateTuning<CarryTuning>("CarryTuning"));
            SetReference(carry, "_seats", seats);
            var table = new GameObject("Dining Table");
            table.transform.SetParent(truck.transform, false);
            var collider = table.AddComponent<BoxCollider2D>();
            SetReference(seats, "_table", collider);
            var dining = table.AddComponent<DiningTable>();
            SetReference(dining, "_seats", seats);
            SetReference(dining, "_tuning", LoadOrCreateTuning<DiningTuning>("DiningTuning"));
            var serve = carry.gameObject.AddComponent<PlayerServe>();
            SetReference(serve, "_table", dining);
            var data = new SerializedObject(seats);
            var items = data.FindProperty("_seats");
            items.arraySize = 4;
            const float seatHeight = 0.3f;
            Sprite seatCard = PrototypeFurniture.LoadCard("DiningSeat", Vector2.one, seatHeight);
            for (int i = 0; i < items.arraySize; i++)
            {
                var body = new GameObject("Seat " + (i + 1));
                body.transform.SetParent(truck.transform, false);
                body.AddComponent<BoxCollider2D>().size = Vector2.one;
                PrototypeFurniture.Create(body.transform, Vector2.one, seatHeight, seatCard, new Color(0.52f, 0.29f, 0.14f));
                items.GetArrayElementAtIndex(i).objectReferenceValue = body.AddComponent<TruckSeat>();
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            collider.size = Vector2.one * TruckSeats.TableSize;
            const float tableHeight = 0.5f;
            Sprite tableCard = PrototypeFurniture.LoadCard("DiningTable", collider.size, tableHeight, hasLegs: true);
            FurnitureVisual visual = PrototypeFurniture.Create(table.transform, collider.size, tableHeight, tableCard,
                new Color(0.72f, 0.5f, 0.28f));

            var prompt = new GameObject("Carry Prompt").AddComponent<TextMesh>();
            prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var renderer = prompt.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = prompt.font.material;
            renderer.sortingOrder = 10;
            prompt.anchor = TextAnchor.MiddleCenter;
            prompt.alignment = TextAlignment.Center;
            prompt.fontSize = 64;
            prompt.characterSize = 0.08f;
            prompt.gameObject.SetActive(false);
            var view = carry.gameObject.AddComponent<CarryPrompt>();
            SetReference(view, "_carry", carry);
            SetReference(view, "_serve", serve);
            SetReference(view, "_camera", camera.transform);
            SetReference(view, "_prompt", prompt);
            CreateMeal(sprite, dining, camera.transform, visual.Surface);
            for (int i = 0; i < seats.Seats.Count; i++)
                CreateSeatMeal(sprite, dining, seats.Seats[i], i);
            return seats;
        }

        private static void CreateSeatMeal(Sprite sprite, DiningTable table, TruckSeat seat, int index)
        {
            var row = new GameObject("Seat Meal").transform;
            row.SetParent(seat.transform, false);
            row.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 5;
            var track = CreateSprite("Track", sprite, new Color(0.12f, 0.1f, 0.15f), 0);
            track.transform.SetParent(row, false);
            track.transform.localPosition = Vector3.right * 0.08f;
            track.transform.localScale = new Vector3(0.84f, 0.07f, 1f);
            var fill = CreateSprite("Progress", sprite, Color.yellow, 1);
            fill.transform.SetParent(track.transform, false);
            var marker = CreateSprite("Dish", sprite, Color.white, 1);
            marker.transform.SetParent(row, false);
            marker.transform.localPosition = Vector3.left * 0.44f;
            marker.transform.localScale = Vector3.one * 0.12f;
            row.gameObject.SetActive(false);

            var view = seat.gameObject.AddComponent<SeatMealView>();
            SetReference(view, "_table", table);
            SetReference(view, "_seat", seat);
            SetReference(view, "_row", row);
            SetReference(view, "_marker", marker);
            SetReference(view, "_fill", fill.transform);
            var data = new SerializedObject(view);
            data.FindProperty("_index").intValue = index;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMesh CreatePortions(Sprite sprite, Transform dish)
        {
            var badge = CreateSprite("Portions", sprite, new Color(0.12f, 0.1f, 0.15f), 3);
            badge.transform.SetParent(dish, false);
            badge.transform.localPosition = new Vector3(0.4f, -0.4f, 0f);
            badge.transform.localScale = Vector3.one * 0.68f;
            var label = new GameObject("Count").AddComponent<TextMesh>();
            label.transform.SetParent(badge.transform, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 64;
            label.characterSize = 0.15f;
            label.color = Color.white;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = label.font.material;
            renderer.sortingOrder = 4;
            return label;
        }

        private static void CreateMeal(Sprite sprite, DiningTable table, Transform camera, Transform surface)
        {
            var view = table.gameObject.AddComponent<DiningTableView>();
            var meal = new GameObject("Table Meal").transform;
            meal.SetParent(table.transform.parent, false);
            meal.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 4;
            var data = new SerializedObject(view);
            var slots = data.FindProperty("_slots");
            var dishes = data.FindProperty("_dishes");
            var portions = data.FindProperty("_portions");
            slots.arraySize = dishes.arraySize = portions.arraySize = DishQueue.Capacity;
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            for (int i = 0; i < DishQueue.Capacity; i++)
            {
                var item = new GameObject("Dish " + i).transform;
                item.SetParent(meal, false);
                item.localPosition = new Vector3(i % 2 - 0.5f, 0.5f - i / 2, 0f);
                item.localScale = Vector3.one * 0.4f;
                var body = UprightVisual.Create(item, "Visual", sprite, Color.white, circle);
                slots.GetArrayElementAtIndex(i).objectReferenceValue = item;
                dishes.GetArrayElementAtIndex(i).objectReferenceValue = body;
                portions.GetArrayElementAtIndex(i).objectReferenceValue = CreatePortions(sprite, body.transform);
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            SetReference(view, "_table", table);
            SetReference(view, "_surface", surface);
            SetReference(view, "_camera", camera);
            SetReference(view, "_meal", meal);
            meal.gameObject.SetActive(false);
        }
    }
}
