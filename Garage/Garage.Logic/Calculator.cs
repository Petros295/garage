using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Garage.Data;

namespace Garage.Logic
{
    /// <summary>Математическое обеспечение ПС «Автомобильный гараж» (формулы (1)–(3) ТЗ).</summary>
    public static class Calculator
    {
        private static readonly Regex PlateRegex =
            new Regex(@"^[АВЕКМНОРСТУХ]\d{3}[АВЕКМНОРСТУХ]{2}\d{2,3}$", RegexOptions.Compiled);

        private static readonly Dictionary<char, char> LatToCyr = new Dictionary<char, char>
        {
            {'A','А'}, {'B','В'}, {'E','Е'}, {'K','К'}, {'M','М'}, {'H','Н'},
            {'O','О'}, {'P','Р'}, {'C','С'}, {'T','Т'}, {'Y','У'}, {'X','Х'}
        };

        public static string NormalizePlate(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var chars = raw.Trim().ToUpperInvariant()
                .Where(c => !char.IsWhiteSpace(c) && c != '-')
                .Select(c => LatToCyr.ContainsKey(c) ? LatToCyr[c] : c)
                .ToArray();
            return new string(chars);
        }

        public static bool IsValidPlate(string normPlate, bool isCustom = false)
        {
            if (string.IsNullOrWhiteSpace(normPlate)) return false;
            if (isCustom) return normPlate.Length >= 4 && normPlate.Length <= 15;
            return PlateRegex.IsMatch(normPlate);
        }

        /// <summary>Формула (1): длительность стоянки Δt_i = t_вых,i - t_вх,i (мин).</summary>
        public static int DurationMinutes(DateTime entry, DateTime? exit)
        {
            var end = exit ?? DateTime.Now;
            return Math.Max(0, (int)Math.Round((end - entry).TotalMinutes));
        }

        /// <summary>Формула (2): число автомобилей на территории в момент времени t: N(t) = Σ δ_i(t).</summary>
        public static int CountPresentAt(IEnumerable<JournalRecord> records, DateTime moment)
        {
            return records.Count(r => r.EntryTime <= moment && (r.ExitTime == null || r.ExitTime > moment));
        }

        /// <summary>Формула (3): средняя длительность стоянки T_ср = (1 / m) * Σ Δt_i (мин).</summary>
        public static decimal AverageDurationMinutes(IEnumerable<JournalRecord> records)
        {
            var done = records.Where(r => r.ExitTime != null).ToList();
            if (done.Count == 0) return 0m;
            decimal sum = done.Sum(r => DurationMinutes(r.EntryTime, r.ExitTime));
            return Math.Round(sum / done.Count, 1);
        }
    }
}
