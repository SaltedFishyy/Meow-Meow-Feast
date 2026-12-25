using MMF.Player;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Shows the action available at the current interaction target.</summary>
    public sealed class CarryPrompt : MonoBehaviour
    {
        [SerializeField] private PlayerCarry _carry = null;
        [SerializeField] private Transform _camera = null;
        [SerializeField] private TextMesh _prompt = null;

        private string _label;

        private void LateUpdate()
        {
            Transform target = _carry.InteractionTarget();
            bool visible = target != null;
            if (_prompt.gameObject.activeSelf != visible) _prompt.gameObject.SetActive(visible);
            if (!visible) return;

            bool binding = _carry.Carrying;
            string label = binding ? "按 E 绑上" : "按 E 扛起";
            if (_label != label)
            {
                _label = label;
                _prompt.text = label;
            }
            _prompt.transform.SetPositionAndRotation(
                target.position + _camera.up * (binding ? 0.85f : 1.5f), _camera.rotation);
        }
    }
}
