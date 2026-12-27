using System;
using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Tracks one pot from the first raw ingredient through collection or burning.</summary>
    public sealed class SoupPotModel
    {
        public enum CookingState { Empty, Cooking, Ready, Burnt }

        private readonly SoupTuning _tuning;
        private readonly ItemDefinition _burntItem;
        private readonly List<ItemDefinition> _ingredients = new();
        private double _progress;
        private double _readyElapsed;

        public SoupPotModel(SoupTuning tuning, ItemDefinition burntItem)
        {
            _tuning = tuning;
            _burntItem = burntItem;
            Ingredients = _ingredients.AsReadOnly();
        }

        public CookingState State { get; private set; }
        public IReadOnlyList<ItemDefinition> Ingredients { get; }
        public ItemDefinition Item { get; private set; }
        public float Progress => (float)_progress;
        public float ReadyElapsed => (float)_readyElapsed;

        /// <summary>Raised after any change of state or contents, including same-state edits.</summary>
        public event Action StateChanged;

        /// <summary>Adds a raw ingredient without restarting cooking.</summary>
        public bool TryPlace(ItemDefinition item)
        {
            if (State != CookingState.Empty && State != CookingState.Cooking) return false;
            if (item == null || item.FryingResult == null || _ingredients.Count >= _tuning.MaxIngredients)
                return false;

            _ingredients.Add(item);
            Store(CookingState.Cooking, item);
            return true;
        }

        /// <summary>Removes the newest ingredient or collects the finished result.</summary>
        public bool TryTakeBack(out ItemDefinition item)
        {
            item = Item;
            if (State == CookingState.Empty) return false;
            if (State == CookingState.Cooking) _ingredients.RemoveAt(_ingredients.Count - 1);
            if (_ingredients.Count > 0)
            {
                Store(CookingState.Cooking, _ingredients[_ingredients.Count - 1]);
                return true;
            }

            _progress = _readyElapsed = 0d;
            Store(CookingState.Empty, null);
            return true;
        }

        /// <summary>Interpolates cooking rates and carries unused seconds into the burn timer.</summary>
        public void Tick(float deltaTime, float stirStrength)
        {
            if (!(deltaTime > 0f)) return;
            if (State == CookingState.Cooking)
            {
                double strength = Mathf.Clamp01(stirStrength);
                double rate = (1d - strength) / _tuning.CookSeconds + strength / _tuning.StirredCookSeconds;
                double remaining = (1d - _progress) / rate;
                // Allow for roundoff when a duration is split across multiple ticks.
                if (remaining - deltaTime > 1e-9)
                {
                    _progress += deltaTime * rate;
                    return;
                }

                _progress = 1d;
                _readyElapsed = Math.Max(0d, deltaTime - remaining);
                var soup = ResolveSoup();
                _ingredients.Clear();
                Store(CookingState.Ready, soup);
            }
            else if (State == CookingState.Ready)
            {
                _readyElapsed += deltaTime;
            }

            if (State == CookingState.Ready && _readyElapsed + 1e-9 >= _tuning.BurnSeconds)
                Store(CookingState.Burnt, _burntItem);
        }

        private ItemDefinition ResolveSoup()
        {
            var soups = _tuning.Soups;
            for (int i = 0; i < soups.Count; i++)
            {
                var soup = soups[i];
                if (soup != null && soup.Dish != null && Matches(soup.Dish.Ingredients)) return soup;
            }
            return _tuning.Stew;
        }

        private bool Matches(IReadOnlyList<ItemDefinition> recipe)
        {
            if (recipe == null || recipe.Count == 0 || recipe.Count != _ingredients.Count) return false;
            // Compare multiplicities without sorting or allocating a temporary collection.
            foreach (var ingredient in _ingredients)
            {
                int balance = 0;
                for (int i = 0; i < recipe.Count; i++)
                {
                    if (_ingredients[i] == ingredient) balance++;
                    if (recipe[i] == ingredient) balance--;
                }
                if (balance != 0) return false;
            }
            return true;
        }

        private void Store(CookingState state, ItemDefinition item)
        {
            State = state;
            Item = item;
            StateChanged?.Invoke();
        }
    }
}
