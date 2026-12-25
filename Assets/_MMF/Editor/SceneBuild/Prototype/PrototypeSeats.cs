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
            var table = CreateSprite("Dining Table", sprite, new Color(0.72f, 0.5f, 0.28f), 1);
            table.transform.SetParent(truck.transform, false);
            var collider = table.gameObject.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            SetReference(seats, "_table", collider);
            var dining = table.gameObject.AddComponent<DiningTable>();
            SetReference(dining, "_seats", seats);
            SetReference(dining, "_tuning", LoadOrCreateTuning<DiningTuning>("DiningTuning"));
            var serve = carry.gameObject.AddComponent<PlayerServe>();
            SetReference(serve, "_table", dining);
            var interactor = new SerializedObject(carry.GetComponent<PlayerInteractor>());
            SetReference(serve, "_station", interactor.FindProperty("_station").objectReferenceValue);
            var data = new SerializedObject(seats);
            var items = data.FindProperty("_seats");
            items.arraySize = 4;
            for (int i = 0; i < items.arraySize; i++)
            {
                var body = CreateSprite("Seat " + (i + 1), sprite, new Color(0.52f, 0.29f, 0.14f), 1);
                body.transform.SetParent(truck.transform, false);
                body.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one;
                items.GetArrayElementAtIndex(i).objectReferenceValue = body.gameObject.AddComponent<TruckSeat>();
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            seats.RefreshLayout();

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
            SetReference(view, "_camera", camera.transform);
            SetReference(view, "_prompt", prompt);
        }
    }
}
