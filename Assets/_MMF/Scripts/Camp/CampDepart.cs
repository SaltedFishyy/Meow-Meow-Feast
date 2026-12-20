using UnityEngine;
using UnityEngine.SceneManagement;

namespace MMF.Camp
{
    /// <summary>Starts a run when the player uses the truck.</summary>
    [RequireComponent(typeof(CampStation))]
    public sealed class CampDepart : MonoBehaviour
    {
        private CampStation _station;

        private void Awake() => _station = GetComponent<CampStation>();
        private void OnEnable() => _station.Used += Depart;
        private void OnDisable() => _station.Used -= Depart;

        private void Depart() => SceneManager.LoadScene("Prototype");
    }
}
