using System;
using System.Collections.Generic;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Fixed world-space outlines relative to the map centre.</summary>
    public sealed class WorldLayout : ScriptableObject
    {
        public enum Kind { Forest, Grassland }

        [Serializable]
        public sealed class Region
        {
            [SerializeField] private Kind _kind;
            [SerializeField] private Vector2[] _points;

            public Kind Type => _kind;
            public IReadOnlyList<Vector2> ControlPoints => _points;

            internal Region(Kind kind, params (int x, int y)[] points)
            {
                _kind = kind;
                _points = Array.ConvertAll(points, p => new Vector2(p.x, p.y));
            }
        }

        [SerializeField] private Region[] _regions = CreateDefaultRegions();

        public IReadOnlyList<Region> Regions => _regions;

        /// <summary>Creates independent outlines for a new map.</summary>
        public static Region[] CreateDefaultRegions() => new[]
        {
            new Region(Kind.Forest, (-57,20), (-48,23), (-36,21), (-27,23), (-19,17), (-22,9),
                (-30,6), (-33,-1), (-42,-4), (-50,1), (-56,-3), (-58,8)),
            new Region(Kind.Forest, (-16,-19), (-10,-14), (-3,-15), (0,-20), (-7,-23)),
            new Region(Kind.Forest, (15,16), (20,13), (26,15), (27,21), (20,23)),
            new Region(Kind.Forest, (47,-19), (52,-16), (57,-18), (56,-23), (49,-23)),
            new Region(Kind.Grassland, (30,8), (38,12), (49,9), (56,14), (58,3), (52,-4),
                (55,-11), (44,-13), (36,-9), (27,-12), (22,-4), (25,3)),
            new Region(Kind.Grassland, (-53,-16), (-46,-12), (-38,-14), (-36,-20), (-44,-23), (-51,-22)),
            new Region(Kind.Grassland, (8,-21), (12,-14), (19,-15), (21,-21), (14,-23))
        };
    }
}
