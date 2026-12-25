using MMF.Run;
using MMF.Player;
using MMF.Truck;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Pauses on the first mission result and restarts the current scene.</summary>
    public sealed class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private TruckHealth _health = null;
        [SerializeField] private RescueGoal _goal = null;
        [SerializeField] private Text _title = null;
        [SerializeField] private Text _hint = null;
        [SerializeField] private PlayerInputReader _playerInput = null;
        [SerializeField] private InputActionAsset _controls = null;
        [SerializeField] private GameObject _overlay = null;

        private InputAction _restart;
        private bool _ended;

        private void Awake()
        {
            _restart = _controls.FindAction("Gameplay/Restart", true).Clone();
            _restart.performed += Restart;
        }

        private void OnEnable()
        {
            _health.Destroyed += ShowDefeat;
            _goal.Completed += ShowVictory;
            _goal.Failed += ShowDefeat;
        }

        private void OnDisable()
        {
            _health.Destroyed -= ShowDefeat;
            _goal.Completed -= ShowVictory;
            _goal.Failed -= ShowDefeat;
            _restart.Disable();
        }

        private void ShowDefeat() => Show(false);
        private void ShowVictory() => Show(true);

        private void Show(bool victory)
        {
            if (_ended) return;
            _ended = true;
            _title.text = victory ? "完成" : "失败";
            _hint.text = "按 R 重新开始";
            Time.timeScale = 0f;
            _playerInput.enabled = false;
            _overlay.SetActive(true);
            _restart.Enable();
        }

        private void Restart(InputAction.CallbackContext context)
        {
            _restart.Disable();
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }

        private void OnDestroy()
        {
            _restart.performed -= Restart;
            _restart.Dispose();
            if (_ended) Time.timeScale = 1f;
        }
    }
}
