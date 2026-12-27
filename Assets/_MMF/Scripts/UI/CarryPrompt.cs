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

        private PlayerDriving _driver;
        private string _label;

        private void Awake() => _driver = _carry.GetComponent<PlayerDriving>();

        private void LateUpdate()
        {
            bool driving = _driver != null && _driver.Driving;
            bool serving = !driving && !_carry.Carrying && _serve.CanServe;
            Transform target = serving || driving ? null : _carry.InteractionTarget();
            bool seat = driving || (!serving && target == null && _driver != null && _driver.CanEnter);
            if (seat) target = _driver.Seat;
            bool visible = serving || target != null;
            if (_prompt.gameObject.activeSelf != visible) _prompt.gameObject.SetActive(visible);
            if (!visible) return;

            bool binding = _carry.Carrying;
            string label = driving ? "按 E 离座" : seat ? "按 E 驾驶" :
                binding ? "按 E 绑上" : serving ? "按 E 上菜" : "按 E 扛起";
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
