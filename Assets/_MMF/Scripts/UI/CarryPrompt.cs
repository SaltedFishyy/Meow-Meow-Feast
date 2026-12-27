using MMF.Player;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Shows the action available at the current interaction target.</summary>
    public sealed class CarryPrompt : MonoBehaviour
    {
        [SerializeField] private PlayerCarry _carry = null;
        [SerializeField] private PlayerServe _serve = null;
        [SerializeField] private Transform _camera = null;
        [SerializeField] private TextMesh _prompt = null;

        private string _label;

        private void LateUpdate()
        {
            bool serving = !_carry.Carrying && _serve.CanServe;
            Transform target = serving ? null : _carry.InteractionTarget();
            bool visible = serving || target != null;
            if (_prompt.gameObject.activeSelf != visible) _prompt.gameObject.SetActive(visible);
            if (!visible) return;

            bool binding = _carry.Carrying;
            string label = binding ? "按 E 绑上" : serving ? "按 E 上菜" : "按 E 扛起";
            if (_label != label)
            {
                _label = label;
                _prompt.text = label;
            }
            _prompt.transform.SetPositionAndRotation(
                (serving ? _serve.TablePosition : target.position) + _camera.up * (binding ? 0.85f : serving ? 2.5f : 1.5f), _camera.rotation);
        }
    }
}
