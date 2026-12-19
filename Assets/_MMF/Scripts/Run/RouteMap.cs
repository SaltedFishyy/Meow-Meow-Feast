using System;
using System.Collections.Generic;

namespace MMF.Run
{
    public enum StationKind { Normal, Hard }

    /// <summary>Inputs for generating a single route.</summary>
    public readonly struct RouteMapSettings
    {
        public int StationCount { get; }
        public int MiddleCount { get; }
        public int LastCount { get; }
        public float HardChance { get; }

        public RouteMapSettings(int stationCount, int middleCount, int lastCount, float hardChance)
        {
            StationCount = stationCount;
            MiddleCount = middleCount;
            LastCount = lastCount;
            HardChance = hardChance;
        }
    }

    /// <summary>Immutable columns of stations and the current position in them.</summary>
    public sealed class RouteMap
    {
        /// <summary>All indices are zero-based. Targets refer to the next column only.</summary>
        public sealed class Station
        {
            public int Column { get; }
            public int Index { get; }
            public StationKind Kind { get; }
            public IReadOnlyList<int> Targets { get; }

            internal Station(int column, int index, StationKind kind, IReadOnlyList<int> targets)
            {
                Column = column;
                Index = index;
                Kind = kind;
                Targets = targets;
            }
        }

        public IReadOnlyList<IReadOnlyList<Station>> Columns { get; }
        public Station Current { get; private set; }
        public int CurrentColumn => Current.Column;
        public bool IsLastColumn => CurrentColumn == Columns.Count - 1;

        private RouteMap(IReadOnlyList<Station>[] columns)
        {
            Columns = Array.AsReadOnly(columns);
            Current = Columns[0][0];
        }

        /// <summary>Generates a route using only the supplied random stream.</summary>
        public static RouteMap Generate(RouteMapSettings settings, Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (settings.StationCount < 1 || settings.MiddleCount < 1 || settings.LastCount < 1 ||
                !(settings.HardChance >= 0 && settings.HardChance <= 1))
                throw new ArgumentOutOfRangeException(nameof(settings));

            var columns = new IReadOnlyList<Station>[settings.StationCount];
            int count = 1;
            for (int column = 0; column < columns.Length; column++)
            {
                int remaining = columns.Length - column - 1;
                int next = remaining == 0 ? 0 : remaining == 1 ? settings.LastCount : settings.MiddleCount;
                var kinds = new StationKind[count];
                if (column > 0) RollKinds(kinds, settings.HardChance, random);
                var stations = new Station[count];
                for (int i = 0; i < count; i++)
                    stations[i] = new Station(column, i, kinds[i], GetTargets(i, count, next, random));
                columns[column] = Array.AsReadOnly(stations);
                count = next;
            }
            return new RouteMap(columns);
        }

        private static void RollKinds(StationKind[] kinds, float chance, Random random)
        {
            int hard = 0;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (random.NextDouble() >= chance) continue;
                kinds[i] = StationKind.Hard;
                hard++;
            }
            if (kinds.Length > 1 && (hard == 0 || hard == kinds.Length))
                kinds[random.Next(kinds.Length)] = hard == 0 ? StationKind.Hard : StationKind.Normal;
        }

        private static IReadOnlyList<int> GetTargets(int index, int count, int next, Random random)
        {
            if (next == 0) return Array.Empty<int>();

            // Round shared boundaries so consecutive ranges cover the next column in order.
            double scale = (double)next / count;
            double center = (index + 0.5) * scale - 0.5;
            int start = (int)Math.Floor(index * scale + 0.5);
            int end = (int)Math.Floor((index + 1) * scale + 0.5);
            if (start == end) return Array.AsReadOnly(new[] { (int)Math.Floor(center + 0.5) });
            // A second edge may share the following station's first target.
            if (end == start + 1 && end < next && end - center <= 1 &&
                (index + 1.5) * scale >= end && random.Next(2) == 1)
                end++;
            var targets = new int[end - start];
            for (int i = 0; i < targets.Length; i++) targets[i] = start + i;
            return Array.AsReadOnly(targets);
        }

        /// <summary>Checks a destination index in the next column.</summary>
        public bool CanMoveTo(int index)
        {
            for (int i = 0; i < Current.Targets.Count; i++)
                if (Current.Targets[i] == index) return true;
            return false;
        }

        /// <summary>Advances one column, leaving the position unchanged on failure.</summary>
        public bool MoveTo(int index)
        {
            if (!CanMoveTo(index)) return false;
            Current = Columns[CurrentColumn + 1][index];
            return true;
        }
    }
}
