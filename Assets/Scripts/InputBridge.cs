using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Brumeval
{
    // Bêta 0.12 : I et C = Sac (inventaire et équipement réunis), K = Compétences, Échap = Réglages, T = Portail de retour.
    // Bêta 0.13 : L = Encyclopédie (« livre »).
    public enum GKey { Up, Down, Left, Right, Attack, Skill1, Skill2, Skill3, Potion, Interact, Switch, Menu, Dodge, Bag, Character, SkillMenu, Portal, Codex, Map }

    public struct PointerInfo
    {
        public int id;
        public Vector2 pos;
        public bool began;
        public bool ended;
    }

    /// Entrées unifiées : fonctionne avec le nouvel Input System comme avec l'ancien,
    /// au doigt (iPhone) comme à la souris et au clavier (Mac).
    public static class InputBridge
    {
        public static readonly List<PointerInfo> Pointers = new List<PointerInfo>();
        // Souris sans clic (ordinateur seulement) : sert aux infobulles au survol. Position en pixels d'écran.
        public static bool HasHover;
        public static Vector2 HoverPos;

        public static void Poll()
        {
            Pointers.Clear();
            HasHover = false;
#if ENABLE_INPUT_SYSTEM
            bool touched = false;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    bool began = t.press.wasPressedThisFrame;
                    bool ended = t.press.wasReleasedThisFrame;
                    if (!t.press.isPressed && !ended) continue;
                    touched = true;
                    Pointers.Add(new PointerInfo { id = t.touchId.ReadValue(), pos = t.position.ReadValue(), began = began, ended = ended });
                }
            }
            var m = Mouse.current;
            if (!touched && m != null)
            {
                bool began = m.leftButton.wasPressedThisFrame;
                bool ended = m.leftButton.wasReleasedThisFrame;
                if (m.leftButton.isPressed || ended)
                    Pointers.Add(new PointerInfo { id = -1, pos = m.position.ReadValue(), began = began, ended = ended });
                if (!Application.isMobilePlatform)
                {
                    HasHover = true;
                    HoverPos = m.position.ReadValue();
                }
            }
#else
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    Pointers.Add(new PointerInfo
                    {
                        id = t.fingerId,
                        pos = t.position,
                        began = t.phase == TouchPhase.Began,
                        ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled
                    });
                }
            }
            else if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
            {
                Pointers.Add(new PointerInfo { id = -1, pos = Input.mousePosition, began = Input.GetMouseButtonDown(0), ended = Input.GetMouseButtonUp(0) });
            }
            if (Input.touchCount == 0 && Input.mousePresent && !Application.isMobilePlatform)
            {
                HasHover = true;
                HoverPos = Input.mousePosition;
            }
#endif
        }

        public static Vector2 KeyboardMove()
        {
            Vector2 v = Vector2.zero;
            if (Held(GKey.Up)) v.y += 1f;
            if (Held(GKey.Down)) v.y -= 1f;
            if (Held(GKey.Left)) v.x -= 1f;
            if (Held(GKey.Right)) v.x += 1f;
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

#if ENABLE_INPUT_SYSTEM
        // Les touches « Key » désignent des positions physiques : Key.W est la touche Z d'un clavier AZERTY.
        static Key[] Keys(GKey k)
        {
            switch (k)
            {
                case GKey.Up: return new[] { Key.W, Key.UpArrow };
                case GKey.Down: return new[] { Key.S, Key.DownArrow };
                case GKey.Left: return new[] { Key.A, Key.LeftArrow };
                case GKey.Right: return new[] { Key.D, Key.RightArrow };
                case GKey.Attack: return new[] { Key.Space };
                // J, K et L ne doublent plus 1, 2 et 3 : K ouvre maintenant le menu Compétences.
                case GKey.Skill1: return new[] { Key.Digit1 };
                case GKey.Skill2: return new[] { Key.Digit2 };
                case GKey.Skill3: return new[] { Key.Digit3 };
                case GKey.Potion: return new[] { Key.R };
                case GKey.Interact: return new[] { Key.E, Key.Enter };
                case GKey.Switch: return new[] { Key.Tab };
                case GKey.Dodge: return new[] { Key.LeftShift, Key.X };
                case GKey.Bag: return new[] { Key.I };
                case GKey.Character: return new[] { Key.C };
                case GKey.SkillMenu: return new[] { Key.K };
                case GKey.Portal: return new[] { Key.T };
                case GKey.Codex: return new[] { Key.L };
                case GKey.Map: return new[] { Key.M };
                default: return new[] { Key.Escape };
            }
        }

        public static bool Held(GKey k)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var key in Keys(k)) if (kb[key].isPressed) return true;
            return false;
        }

        public static bool Down(GKey k)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var key in Keys(k)) if (kb[key].wasPressedThisFrame) return true;
            return false;
        }
#else
        static KeyCode[] Keys(GKey k)
        {
            switch (k)
            {
                case GKey.Up: return new[] { KeyCode.Z, KeyCode.W, KeyCode.UpArrow };
                case GKey.Down: return new[] { KeyCode.S, KeyCode.DownArrow };
                case GKey.Left: return new[] { KeyCode.Q, KeyCode.A, KeyCode.LeftArrow };
                case GKey.Right: return new[] { KeyCode.D, KeyCode.RightArrow };
                case GKey.Attack: return new[] { KeyCode.Space };
                case GKey.Skill1: return new[] { KeyCode.Alpha1 };
                case GKey.Skill2: return new[] { KeyCode.Alpha2 };
                case GKey.Skill3: return new[] { KeyCode.Alpha3 };
                case GKey.Potion: return new[] { KeyCode.R };
                case GKey.Interact: return new[] { KeyCode.E, KeyCode.Return };
                case GKey.Switch: return new[] { KeyCode.Tab };
                case GKey.Dodge: return new[] { KeyCode.LeftShift, KeyCode.X };
                case GKey.Bag: return new[] { KeyCode.I };
                case GKey.Character: return new[] { KeyCode.C };
                case GKey.SkillMenu: return new[] { KeyCode.K };
                case GKey.Portal: return new[] { KeyCode.T };
                case GKey.Codex: return new[] { KeyCode.L };
                case GKey.Map: return new[] { KeyCode.M };
                default: return new[] { KeyCode.Escape };
            }
        }

        public static bool Held(GKey k)
        {
            foreach (var key in Keys(k)) if (Input.GetKey(key)) return true;
            return false;
        }

        public static bool Down(GKey k)
        {
            foreach (var key in Keys(k)) if (Input.GetKeyDown(key)) return true;
            return false;
        }
#endif
    }
}
