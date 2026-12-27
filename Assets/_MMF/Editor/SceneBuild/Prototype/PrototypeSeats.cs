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
        internal static void Create(Sprite sprite, PlayerCarry carry, TruckArea truck, Camera camera)
        {
            var seats = truck.gameObject.AddComponent<TruckSeats>();
            SetReference(seats, "_truck", truck);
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
            var interactor = new SerializedObject(carry.GetComponent<PlayerInteractor>());
            SetReference(serve, "_station", interactor.FindProperty("_station").objectReferenceValue);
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
            seats.RefreshLayout();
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
            slots.arraySize = dishes.arraySize = DishQueue.Capacity;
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
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            var bar = new GameObject("Eating Progress").transform;
            bar.SetParent(meal, false);
            bar.localScale = new Vector3(0.7f, 1f, 1f);
            var background = CreateSprite("Background", sprite, new Color(0.12f, 0.1f, 0.15f), 2);
            background.transform.SetParent(bar, false);
            background.transform.localScale = new Vector3(1f, 0.12f, 1f);
            var fill = CreateSprite("Fill", sprite, new Color(1f, 0.8f, 0.3f), 3);
            fill.transform.SetParent(bar, false);
            SetReference(view, "_table", table);
            SetReference(view, "_surface", surface);
            SetReference(view, "_camera", camera);
            SetReference(view, "_meal", meal);
            SetReference(view, "_bar", bar);
            SetReference(view, "_fill", fill.transform);
            meal.gameObject.SetActive(false);
        }
    }
}
