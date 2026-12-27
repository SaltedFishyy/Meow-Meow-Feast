using System;
using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Species whose preferences have been discovered in this scene.</summary>
    public sealed class SpeciesKnowledge : MonoBehaviour
    {
        private readonly HashSet<SpeciesDefinition> _known = new HashSet<SpeciesDefinition>();

        /// <summary>Raised once per species, after its first favorite meal.</summary>
        public event Action<SpeciesDefinition> Discovered;

        /// <summary>Whether the preference is already visible this run.</summary>
        public bool IsKnown(SpeciesDefinition species) => species != null && _known.Contains(species);

        /// <summary>Records a favorite meal, ignoring customers without a species.</summary>
        public void RecordFavorite(SpeciesDefinition species)
        {
            if (species != null && _known.Add(species)) Discovered?.Invoke(species);
        }
    }
}
