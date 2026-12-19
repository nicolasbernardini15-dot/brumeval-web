#if UNITY_EDITOR
using System.Reflection;
using UnityEngine;

namespace Brumeval
{
    /// Raccourcis de test, seulement dans l'éditeur Unity (absents de la version web).
    /// F5 : +1 000 XP au groupe · F6 : Marais · F7 : Chapelle · F8 : Puits / crypte · F9 : Lisière
    /// F10 : un légendaire pour le héros contrôlé · F11 : les 34 aspects au recueil (qualité 80)
    /// Chapitre 1 : Maj+F6 : le village de nuit (« La nuit bleue » mise en cours, meutes et Passeur)
    /// · Maj+F7 : Galerie des Veilleurs · Maj+F8 : Salle de l'Œil (Braise de Veille donnée) · F12 : les 6 mots
    /// apprenables du chapitre 1.
    public class DebugCheats : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("DebugCheats");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            go.AddComponent<DebugCheats>();
        }

        void Update()
        {
            if (Game.I == null || Game.I.party.Count == 0) return;
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.F5))
            {
                var m = typeof(Game).GetMethod("GainXp", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (m != null) foreach (var p in Game.I.party) m.Invoke(Game.I, new object[] { p, 1000 });
            }
            if (Input.GetKeyDown(KeyCode.F6))
            {
                if (shift) Night();
                else Go("marais");
            }
            if (Input.GetKeyDown(KeyCode.F7)) Go(shift ? "galerie" : "chapelle");
            if (Input.GetKeyDown(KeyCode.F8))
            {
                if (shift)
                {
                    // La Salle de l'Œil : il faut la Braise de Veille pour rallumer les brasiers.
                    if (Game.I.Count("braise_veille") <= 0) Game.I.GiveItem("braise_veille", 1);
                    Go("oeil");
                }
                else Go("crypte");
            }
            if (Input.GetKeyDown(KeyCode.F9)) Go("lisiere");
            if (Input.GetKeyDown(KeyCode.F10))
            {
                var L = Game.I.Leader;
                var it = Database.RollLegend(L != null ? Mathf.Max(5, L.level) : 5, Game.I.party, -1, true, L, true);
                if (it != null) { Game.I.GiveItem(it.id, 1); Debug.Log("Triche F10 : " + it.name); }
            }
            if (Input.GetKeyDown(KeyCode.F11))
                foreach (var a in Database.Aspects) Game.I.codex[a.id] = 80;
            if (Input.GetKeyDown(KeyCode.F12)) Game.I.LearnWords("aul ten han kel oun ess", "triche");
        }

        static void Go(string id)
        {
            if (!Database.Maps.ContainsKey(id)) { Debug.LogWarning("Carte inconnue : " + id); return; }
            World.Load(id, '<');
        }

        /// Le village de nuit : « La nuit bleue » passe en cours (sans l'aube), puis le village devient sa carte de nuit.
        static void Night()
        {
            var g = Game.I;
            g.qState["q_nuit"] = 1;
            g.flags.Remove(Database.FlagDawn);
            g.nightReplay = false;
            World.Load(Database.TownMap, '>');
            g.UpdateObjective();
        }
    }
}
#endif
