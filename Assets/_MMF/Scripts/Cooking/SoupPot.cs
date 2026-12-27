using System.Collections.Generic;
using MMF.Data;
using UnityEngine;
using CookingState = MMF.Cooking.SoupPotModel.CookingState;

namespace MMF.Cooking
{
    /// <summary>Simulates the pot independently of its views and carried state.</summary>
    [RequireComponent(typeof(CookStation))]
    public sealed class SoupPot : MonoBehaviour
    {
        [SerializeField] private CookStation _station = null;
        [SerializeField] private SoupTuning _tuning = null;
        private SoupPotModel _model;

        public CookingState State => _model.State;
        public ItemDefinition Item => _model.Item;
        public IReadOnlyList<ItemDefinition> Ingredients => _model.Ingredients;
        public float Progress => _model.Progress;
        public float WarningElapsed => _model.ReadyElapsed - Mathf.Max(0f, _tuning.BurnSeconds - _tuning.BurnWarningSeconds);
        public float StirTurnsPerSecond { get; private set; }

        private void Awake()
        {
            _model = new SoupPotModel(_tuning, _station.BurntItem);
            _model.StateChanged += SyncContents;
        }

        private void Update() => _model.Tick(Time.deltaTime,
            Mathf.Clamp01(Mathf.Abs(StirTurnsPerSecond) / _tuning.TurnsPerSecond));

        private void SyncContents()
        {
            if (State != CookingState.Cooking) StirTurnsPerSecond = 0f;
            _station.SetContents(Item);
        }

        /// <summary>Accepts signed speed so the view can follow the gesture direction.</summary>
        public void SetStirSpeed(float speed) => StirTurnsPerSecond = State == CookingState.Cooking ? speed : 0f;

        /// <summary>Adds one raw ingredient.</summary>
        public bool TryPlace(ItemDefinition item) => _model.TryPlace(item);

        /// <summary>Collects the newest ingredient or finished dish.</summary>
        public bool TryTakeBack(out ItemDefinition item) => _model.TryTakeBack(out item);
    }
}
