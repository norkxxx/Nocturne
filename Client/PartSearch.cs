using System;
using System.Text;
using EFT;
using EFT.UI.DragAndDrop;
using UnityEngine;

namespace Nocturne
{
    // One entry per native view. Never assume that EFT's inventory collection is in
    // display order. Identically named parts can have different inventory states.
    internal static class PartSearch
    {
        internal static string Read(RectTransform cell)
        {
            if (!cell) return "";
            var view = cell.GetComponentInChildren<ItemView>(true);
            if (!view) return "";
            var item = view.Item;
            if (item == null) return "";
            string full = null, shortName = null;
            // A third-party item may be missing one of its localization keys.
            try { full = item.LocalizedName(); } catch (Exception) { }
            try { shortName = item.LocalizedShortName(); } catch (Exception) { }
            if (string.IsNullOrWhiteSpace(full)) full = item.Name;
            if (string.IsNullOrWhiteSpace(shortName)) shortName = item.ShortName;
            return Index(full, shortName);
        }

        // Retain word boundaries for ordinary substrings, and a compact spelling
        // for model numbers, so "AK74" also matches "AK-74" and "AK 74".
        internal static string Index(string full, string shortName)
        {
            string a = Normalize(full), b = Normalize(shortName);
            return a + "\n" + b + "\n" + a.Replace(" ", "") + "\n" + b.Replace(" ", "");
        }
        static string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            var line = new StringBuilder(input.Length);
            bool gap = false;
            for (int i = 0; i < input.Length; i++) {
                char c = char.ToLowerInvariant(input[i]);
                if (c == 'ё') c = 'е';
                if (c == '×' || (c == 'х' && i > 0 && char.IsDigit(input[i-1]))) c = 'x';
                if (!char.IsLetterOrDigit(c)) { gap = line.Length > 0; continue; }
                if (gap) line.Append(' ');
                line.Append(c);
                gap = false;
            }
            return line.ToString();
        }
        internal static string[] Terms(string query) =>
            Normalize(query).Split(new[]{' '}, StringSplitOptions.RemoveEmptyEntries);
        internal static bool Matches(string name, string[] terms)
        {
            foreach (string term in terms)
                if (name.IndexOf(term, StringComparison.Ordinal) < 0) return false;
            return true;
        }
    }
}
