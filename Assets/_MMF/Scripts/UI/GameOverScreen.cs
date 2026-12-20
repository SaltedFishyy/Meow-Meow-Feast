using MMF.Camp;
using MMF.Run;
using MMF.Player;
using MMF.Truck;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Shows run rewards and returns to camp on defeat or restarts on victory.</summary>
    public sealed class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private TruckHealth _health = null;
        [SerializeField] private RunController _run = null;
        [SerializeField] private RunCoins _runCoins = null;
        [SerializeField] private Text _title = null;
        [SerializeField] private Text _coins = null;
        [SerializeField] private Text _hint = null;
        [SerializeField] private PlayerInputReader _playerInput = null;
        [SerializeField] private InputActionAsset _controls = null;
        [SerializeField] private GameObject _overlay = null;

        private InputAction _restart;
        private bool _ended;
        private bool _victory;

        private void Awake()
        {
            _restart = _controls.FindAction("Gameplay/Restart", true).Clone();
            _restart.performed += Restart;
        }

        private void OnEnable()
        {
            _health.Destroyed += ShowDefeat;
            _run.RunCompleted += ShowVictory;
        }

        private void OnDisable()
        {
            _health.Destroyed -= ShowDefeat;
            _run.RunCompleted -= ShowVictory;
            _restart.Disable();
        }

        private void ShowDefeat() => Show(false);
        private void ShowVictory() => Show(true);

        private void Show(bool victory)
        {
            if (_ended) return;
            _ended = true;
            _victory = victory;
            _title.text = victory ? "通关" : "失败";
            _coins.text = $"本局获得 猫币 {_runCoins.Earned}";
            _hint.text = victory ? "按 R 重新开始" : "按 R 回营地";
            Time.timeScale = 0f;
            _playerInput.enabled = false;
            _overlay.SetActive(true);
            _restart.Enable();
        }

        private void Restart(InputAction.CallbackContext context)
        {
            _restart.Disable();
            Time.timeScale = 1f;
            if (_victory) SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
            else SceneManager.LoadSceneAsync("Camp");
        }

        private void OnDestroy()
        {
            _restart.performed -= Restart;
            _restart.Dispose();
            if (_ended) Time.timeScale = 1f;
        }
    }
}
