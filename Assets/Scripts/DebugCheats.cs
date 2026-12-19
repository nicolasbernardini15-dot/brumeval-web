#if UNITY_EDITOR
using System.Reflection;
using UnityEngine;

namespace Brumeval
{
    /// Raccourcis de test, seulement dans l'éditeur Unity (absents de la version web).
    /// F5 : +1 000 XP au groupe · F6 : Marais · F7 : Chapelle · F8 : Puits / crypte · F9 : Lisière
    /// F10 : un légendaire pour le héros contrôlé · F11 : les 32 aspects au recueil (qualité 80)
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
            if (Input.GetKeyDown(KeyCode.F5))
            {
                var m = typeof(Game).GetMethod("GainXp", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (m != null) foreach (var p in Game.I.party) m.Invoke(Game.I, new object[] { p, 1000 });
            }
            if (Input.GetKeyDown(KeyCode.F6)) Go("marais");
            if (Input.GetKeyDown(KeyCode.F7)) Go("chapelle");
            if (Input.GetKeyDown(KeyCode.F8)) Go("crypte");
            if (Input.GetKeyDown(KeyCode.F9)) Go("lisiere");
            if (Input.GetKeyDown(KeyCode.F10))
            {
                var L = Game.I.Leader;
                var it = Database.RollLegend(L != null ? Mathf.Max(5, L.level) : 5, Game.I.party, -1, true, L, true);
                if (it != null) { Game.I.GiveItem(it.id, 1); Debug.Log("Triche F10 : " + it.name); }
            }
            if (Input.GetKeyDown(KeyCode.F11))
                foreach (var a in Database.Aspects) Game.I.codex[a.id] = 80;
        }

        static void Go(string id)
        {
            if (!Database.Maps.ContainsKey(id)) { Debug.LogWarning("Carte inconnue : " + id); return; }
            World.Load(id, '<');
        }
    }
}
#endif
