using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// On-screen names for Sink &amp; Soar. The puzzles and scenes were written with the old names
    /// (Ember = height, Tide = weight, Waygate Isles); this swaps them in everything the player reads:
    /// every UI Text and 3D TextMesh when a scene loads, plus hints and objectives as they appear.
    /// Object names and code keep the old words, so nothing that finds objects by name breaks.
    /// </summary>
    public static class CastNames
    {
        static readonly Regex Words = new Regex(@"\b(Ember|Tide|EMBER|TIDE|Waygate Isles|WAYGATE ISLES)\b");

        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return Words.Replace(text, m =>
            {
                switch (m.Value)
                {
                    case "Ember": return "Soar";
                    case "Tide": return "Sink";
                    case "EMBER": return "SOAR";
                    case "TIDE": return "SINK";
                    case "WAYGATE ISLES": return "SINK & SOAR";
                    default: return "Sink & Soar";
                }
            });
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            Sweep();
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode) => Sweep();

        public static void Sweep()
        {
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t && !string.IsNullOrEmpty(t.text)) t.text = Apply(t.text);
            foreach (var t in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t && !string.IsNullOrEmpty(t.text)) t.text = Apply(t.text);
        }
    }
}
