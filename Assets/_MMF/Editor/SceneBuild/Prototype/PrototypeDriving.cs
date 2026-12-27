using MMF.Data;
using MMF.Player;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeDriving
    {
        internal static void Create(TruckDrive drive, TruckLayout layout, PlayerBackpack player, DriveTuning tuning)
        {
            var seat = new GameObject("Driver Seat");
            seat.transform.SetParent(drive.transform, false);
            var box = seat.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;
            const float height = .55f;
            var card = PrototypeFurniture.LoadCard("DriverSeat", Vector2.one, height);
            Color teal = new Color(.12f, .82f, .78f);
            var visual = PrototypeFurniture.Create(seat.transform, Vector2.one, height, card, teal);
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            Color rim = new Color(.08f, .12f, .2f);
            Part("Wheel", circle, rim, 1, .68f, .68f);
            Part("Inset", circle, teal, 2, .52f, .52f);
            Part("Crossbar", square, rim, 3, .56f, .07f);
            Part("Spoke", square, rim, 3, .07f, .3f).localPosition = Vector3.down * .15f;
            Part("Hub", circle, rim, 4, .22f, .22f);

            SetReference(layout, "_driver", seat.transform);
            var driver = player.gameObject.AddComponent<PlayerDriving>();
            SetReference(driver, "_drive", drive);
            SetReference(driver, "_seat", box);
            SetReference(driver, "_tuning", tuning);

            Transform Part(string name, Sprite sprite, Color color, int order, float width, float sizeY)
            {
                var part = CreateSprite(name, sprite, color, order).transform;
                part.SetParent(visual.Surface, false);
                part.localScale = new Vector3(width, sizeY, 1f);
                return part;
            }
        }
    }
}
