using MMF.Combat;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Shakes only the body sprite and shows the rope warning above it.</summary>
    public sealed class BoundZombieView : MonoBehaviour
    {
        private const float Amplitude = 0.14f;
        private const float CyclesPerSecond = 8f;

        [SerializeField] private BoundZombie _binding = null;
        [SerializeField] private Transform _visual = null;
        [SerializeField] private Transform _camera = null;
        [SerializeField] private TextMesh _prompt = null;
        private Vector3 _rest;

        private void Awake() => _rest = _visual.localPosition;

        private void LateUpdate()
        {
            if (!_binding.IsBoundAt(Time.timeAsDouble))
            {
                enabled = false;
                return;
            }

            if (!_prompt.gameObject.activeSelf) _prompt.gameObject.SetActive(true);
            float offset = Amplitude * Mathf.Sin(Time.time * CyclesPerSecond * 2f * Mathf.PI);
            _visual.localPosition = _rest + Vector3.right * offset;
            _prompt.transform.SetPositionAndRotation(
                transform.position + _camera.up * 1.5f - _camera.forward * 3f, _camera.rotation);
        }

        private void OnDisable()
        {
            if (!_prompt.gameObject.activeSelf) return;
            _visual.localPosition = _rest;
            _prompt.gameObject.SetActive(false);
        }
    }
}
