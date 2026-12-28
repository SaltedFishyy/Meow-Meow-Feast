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
            Transform mount = visual.Surface;
            // The cab faces right, so the backrest shows on the left of the driver.
            Part("Backrest", square, new Color(.06f, .5f, .48f), 1, .24f, .9f).localPosition = new Vector3(-.5f, .3f);

            Transform wheel = new GameObject("Steering Wheel").transform;
            wheel.SetParent(seat.transform, false);
            wheel.localPosition = new Vector3(.62f, 0f, -.55f);
            wheel.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 3;
            wheel.localScale = new Vector3(.75f, .9f, 1f);
            mount = wheel;
            Part("Wheel", circle, rim, 1, .68f, .68f);
            Part("Inset", circle, new Color(.32f, .38f, .48f), 2, .52f, .52f);
            Part("Crossbar", square, rim, 3, .56f, .07f);
            Part("Spoke", square, rim, 3, .07f, .3f).localPosition = Vector3.down * .15f;
            Part("Hub", circle, rim, 4, .22f, .22f);

            SetReference(layout, "_driver", seat.transform);
            var cab = drive.gameObject.AddComponent<TruckCabVisual>();
            SetReference(cab, "_seat", seat.transform);
            SetReference(cab, "_steering", wheel);
            drive.gameObject.AddComponent<TruckTrim>();
            var motion = drive.gameObject.AddComponent<TruckMotion>();
            SetReference(motion, "_tuning", tuning);
            SetReference(motion, "_puffSprite", circle);
            var driver = player.gameObject.AddComponent<PlayerDriving>();
            SetReference(driver, "_drive", drive);
            SetReference(driver, "_seat", box);
            SetReference(driver, "_tuning", tuning);
            SetReference(driver, "_visualTuning", LoadOrCreateTuning<VisualTuning>("VisualTuning"));

            Transform Part(string name, Sprite sprite, Color color, int order, float width, float sizeY)
            {
                var part = CreateSprite(name, sprite, color, order).transform;
                part.SetParent(mount, false);
                part.localScale = new Vector3(width, sizeY, 1f);
                return part;
            }
        }
    }
}
