using MMF.Run;
using MMF.Player;
using MMF.Truck;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Pauses a finished run and reloads its scene on restart input.</summary>
    public sealed class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private TruckHealth _health = null;
        [SerializeField] private RunController _run = null;
        [SerializeField] private Text _title = null;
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
            _run.RunCompleted += ShowVictory;
        }

        private void OnDisable()
        {
            _health.Destroyed -= ShowDefeat;
            _run.RunCompleted -= ShowVictory;
            _restart.Disable();
        }

        private void ShowDefeat() => Show("失败");
        private void ShowVictory() => Show("通关");

        private void Show(string title)
        {
            if (_ended) return;
            _ended = true;
            _title.text = title;
            Time.timeScale = 0f;
            _playerInput.enabled = false;
            _overlay.SetActive(true);
            _restart.Enable();
        }

        private void Restart(InputAction.CallbackContext context)
        {
            _restart.Disable();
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
