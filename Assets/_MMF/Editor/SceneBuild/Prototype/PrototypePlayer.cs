using MMF.Core;
using MMF.Combat;
using MMF.Player;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypePlayer
    {
        internal static Camera CreateCamera(CameraTuning tuning)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Quaternion rotation = Quaternion.Euler(tuning.Pitch - 90f, 0f, 0f);
            cameraObject.transform.SetPositionAndRotation(rotation * Vector3.back * FollowCamera.CameraDistance, rotation);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = tuning.InsideSize * Mathf.Sin(tuning.Pitch * Mathf.Deg2Rad);
            camera.farClipPlane = FollowCamera.CameraDistance * 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.13f);
            return camera;
        }

        internal static PlayerBackpack CreatePlayer(Sprite sprite, InputActionAsset controls)
        {
            GameObject player = new GameObject("Player");
            SpriteRenderer playerVisual = CreateUprightVisual(player.transform, "Player Visual", sprite,
                new Color(1f, 0.69f, 0.24f));
            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
            playerCollider.size = Vector2.one;
            PlayerHealth health = player.AddComponent<PlayerHealth>();
            PlayerHealthTuning healthTuning = LoadOrCreateTuning<PlayerHealthTuning>("PlayerHealthTuning");
            SetReference(health, "_tuning", healthTuning);
            PlayerTuning tuning = LoadOrCreateTuning<PlayerTuning>("PlayerTuning");
            PlayerMovement movement = player.AddComponent<PlayerMovement>();
            SetReference(movement, "_tuning", tuning);
            PlayerHitReaction hitReaction = player.AddComponent<PlayerHitReaction>();
            SetReference(hitReaction, "_health", health);
            SetReference(hitReaction, "_tuning", healthTuning);
            SetReference(hitReaction, "_movement", movement);
            SetReference(hitReaction, "_body", body);
            SetReference(hitReaction, "_collider", playerCollider);
            SetReference(hitReaction, "_renderer", playerVisual);
            PlayerShove shove = player.AddComponent<PlayerShove>();
            SetReference(shove, "_hitReaction", hitReaction);
            SetReference(shove, "_tuning", tuning);
            SetReference(shove, "_movement", movement);
            SetReference(shove, "_body", body);
            PlayerBackpack backpack = player.AddComponent<PlayerBackpack>();
            SetReference(backpack, "_tuning", LoadOrCreateTuning<BackpackTuning>("BackpackTuning"));
            SpriteRenderer icon = CreateSprite("Held Item", sprite, Color.white, 2);
            icon.transform.SetParent(playerVisual.transform.parent, false);
            icon.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            icon.transform.localScale = Vector3.one * 0.25f;
            icon.enabled = false;
            SetReference(backpack, "_itemSprite", sprite);
            SetReference(backpack, "_shadowSprite", AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
            SetReference(backpack, "_heldIcon", icon);
            SetReference(backpack, "_failureSprite", PrototypeCooking.LoadMark(false));
            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            PlayerCarry carry = player.AddComponent<PlayerCarry>();
            SetReference(carry, "_tuning", LoadOrCreateTuning<CarryTuning>("CarryTuning"));
            PlayerThrow playerThrow = player.AddComponent<PlayerThrow>();
            SetReference(playerThrow, "_tuning", LoadOrCreateTuning<ThrowTuning>("ThrowTuning"));
            SetReference(playerThrow, "_backpack", backpack);
            SetReference(playerThrow, "_interactor", interactor);
            GameObject arrow = new GameObject("Throw Arrow");
            arrow.transform.SetParent(player.transform, false);
            MeshFilter arrowFilter = arrow.AddComponent<MeshFilter>();
            MeshRenderer arrowRenderer = arrow.AddComponent<MeshRenderer>();
            arrowRenderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            arrowRenderer.sortingOrder = 5;
            arrowRenderer.enabled = false;
            ThrowArrow throwArrow = arrow.AddComponent<ThrowArrow>();
            SetReference(throwArrow, "_throw", playerThrow);
            SetReference(throwArrow, "_meshFilter", arrowFilter);
            SetReference(throwArrow, "_meshRenderer", arrowRenderer);
            PlayerInputReader reader = player.AddComponent<PlayerInputReader>();
            SerializedObject readerData = new SerializedObject(reader);
            readerData.FindProperty("_controls").objectReferenceValue = controls;
            readerData.ApplyModifiedPropertiesWithoutUndo();
            PlayerDowned downed = player.AddComponent<PlayerDowned>();
            SetReference(downed, "_tuning", healthTuning);

            TextMesh countdown = new GameObject("Revive Countdown").AddComponent<TextMesh>();
            countdown.transform.SetParent(playerVisual.transform.parent, false);
            countdown.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MeshRenderer countdownRenderer = countdown.GetComponent<MeshRenderer>();
            countdownRenderer.sharedMaterial = countdown.font.material;
            countdownRenderer.sortingOrder = 6;
            countdown.anchor = TextAnchor.MiddleCenter;
            countdown.alignment = TextAlignment.Center;
            countdown.color = Color.white;
            countdown.characterSize = 0.1f;
            countdown.gameObject.SetActive(false);

            PlayerDownedView downedView = player.AddComponent<PlayerDownedView>();
            SetReference(downedView, "_health", health);
            SetReference(downedView, "_downed", downed);
            SetReference(downedView, "_visual", playerVisual);
            SetReference(downedView, "_countdown", countdown);
            SetReference(downedView, "_heldIcon", icon.gameObject);
            return backpack;
        }
    }
}
