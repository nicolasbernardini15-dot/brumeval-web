using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.13 « Les légendaires » : suite d'Actor. L'aspect actif d'un héros, les contrôles (étourdi, gelé,
    /// ralenti, ébranlé), le bouclier des aspects, et le code de chacun des 32 aspects. Actor.cs ne contient que
    /// des appels d'une ligne vers ce fichier (« Asp… »). Réglages : Aspects.cs. Spec : specs/legendaires-0.13.md § 3.
    public partial class Actor
    {
        /// Nature d'un contrôle passé à Control.
        public const int CtlStun = 0, CtlFreeze = 1, CtlSlow = 2;

        static readonly Color FrozenTint = new Color(0.62f, 0.85f, 1f);
        static readonly Color IceBlade = new Color(0.7f, 0.92f, 1f, 0.9f);
        static readonly Color IceTrail = new Color(0.6f, 0.88f, 1f, 0.5f);
        static readonly Color StarColor = new Color(1f, 0.92f, 0.35f);
        static readonly Color SteelFx = new Color(0.75f, 0.82f, 0.92f, 0.55f);
        static readonly Color CandleFx = new Color(1f, 0.9f, 0.5f, 0.25f);
        static readonly Color EmberFx = new Color(1f, 0.5f, 0.15f, 0.3f);
        static readonly Color FrostFx = new Color(0.6f, 0.85f, 1f, 0.3f);
        static readonly Color ChainGold = new Color(1f, 0.88f, 0.45f, 0.85f);
        static readonly Color PrismFx = new Color(1f, 0.97f, 0.8f, 1f);
        static readonly Color ShieldGold = new Color(1f, 0.85f, 0.4f, 1f);
        static readonly Color DaggerFx = new Color(0.86f, 0.88f, 0.92f, 1f);
        static readonly Color BarkFx = new Color(0.6f, 0.42f, 0.25f, 0.6f);
        static readonly Color SmallBlue = new Color(0.55f, 0.75f, 1f);

        // --- Aspect actif (posé par Recompute) : celui du premier objet légendaire dans l'ordre Arme, Amulette, Anneaux,
        // Torse, Tête, Mains, Pieds. Nul si le héros n'en porte pas, ou si l'aspect est celui d'une autre classe.
        public AspectDef aspect;
        public float aspV;                      // sa valeur (part, secondes, cases ou PM)
        public int aspSlot = -1;                // emplacement du légendaire qui compte (-1 = aucun)
        // --- États posés par les aspects
        public float frozenUntil, shakenUntil;  // gelé (+20 % de dégâts subis, pas de recul), ébranlé (+10 %)
        public float ward, wardUntil;           // bouclier des aspects, absorbé avant le Bouclier de mana
        public float provokeUntil;              // Provocation en cours (Ronces de fer)
        public float plaieUntil;                // saignement de la Plaie lente sur ce monstre…
        public Actor plaieSrc;                  // …et qui l'a posé
        public Actor vulnSrc;                   // qui a exposé ce monstre (Contagion)
        public int vulnJumps;                   // sauts déjà faits par cette Faiblesse
        public float hasteUntil, hasteK;        // Vent de lande : vitesse de marche en plus
        public float mistUntil;                 // Dernière brume : intouchable et à demi transparent
        float nextBasicBonus;                   // Vent de lande : bonus du prochain coup de base
        float mistReadyAt, barkReadyAt, trailReadyAt;
        float lanternReadyAt;                   // chapitre 1 : Lanterne sourde, prochaine onde possible
        bool mistNow;                           // le coup en cours déclenche la Dernière brume
        int volleyLeft;                         // Repli de chasse : carreaux triples restants
        float volleyUntil;
        int inkCount;                           // Encrier : étincelles qui ont touché
        Vector2 aspFrom;                        // point de départ de la mobilité en cours
        readonly List<Actor> whirlWho = new List<Actor>();      // Ronde gelée : coups reçus par ennemi pendant ce Tourbillon
        readonly List<int> whirlN = new List<int>();
        readonly List<Actor> chainSeen = new List<Actor>();     // Ombre chaînée : ennemis déjà frappés

        /// Nom propre d'une élite placée par le level-designer (« Grand Tourbier »), "" sinon.
        public string EliteName { get { return elite ? customName : ""; } }

        /// Vrai si l'aspect actif de ce héros est « id ». C'est l'appel à mettre dans chaque point d'accroche.
        public bool Asp(string id) { return aspect != null && aspect.id == id; }

        /// Force des effets visuels d'un aspect : pleins pour le héros contrôlé, discrets pour un compagnon.
        float AspFx { get { return Game.I != null && Game.I.Leader == this ? 1f : Feel.AllyFxAlpha; } }

        static Color Faded(Color c, float k) { return new Color(c.r, c.g, c.b, c.a * k); }

        static Vector2 Turn(Vector2 d, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
        }

        /// Cherche l'aspect actif dans l'équipement (appelé à la fin de Recompute). La règle « un seul légendaire
        /// par héros » ne peut pas être contournée : même avec deux objets orange, un seul aspect est lu.
        void RecomputeAspect()
        {
            aspect = null;
            aspV = 0f;
            aspSlot = -1;
            if (cls == null) return;
            var order = Database.LegendOrder;
            for (int i = 0; i < order.Length; i++)
            {
                var it = Database.Item(gear[order[i]]);
                if (!Database.IsLegend(it)) continue;
                aspSlot = order[i];
                var a = Database.Aspect(it.aspectId);
                // Aspect d'une autre classe : l'objet compte pour ses chiffres, son pouvoir reste éteint.
                if (Database.AspectServes(a, cls))
                {
                    aspect = a;
                    aspV = it.aspectVal;
                }
                return;
            }
        }

        /// La compétence « id » redevient prête tout de suite, toutes charges revenues (Plaie lente).
        public void SkillReady(string id)
        {
            int i = cls != null ? cls.Index(id) : -1;
            if (i < 0 || i >= charges.Length) return;
            charges[i] = MaxCharges(i);
            chargeAt[i] = 0f;
        }

        // ------------------------------------------------------------------ contrôles

        /// Étourdit, gèle ou ralentit ce combattant pendant « seconds ». La Brume collante de « src » allonge la
        /// durée. « byAspect » : le contrôle vient d'un aspect ; un boss ou une élite « Enracinée » n'est alors
        /// ni étourdi ni gelé, mais ébranlé pendant la même durée (+10 % de dégâts subis). Les contrôles des
        /// compétences d'avant la 0.13 passent aussi par ici (« byAspect » faux) et gardent leur effet d'origine.
        /// « k » : part de la vitesse gardée par un ralentissement.
        public void Control(Actor src, int type, float seconds, float k = 0.5f, bool byAspect = false)
        {
            if (dead || seconds <= 0f) return;
            if (src != null && src.Asp("asp_brume_collante")) seconds *= 1f + src.aspV;
            if (type == CtlSlow) { Slow(seconds, k); return; }
            if (byAspect && mob != null && (mob.boss || Rooted)) { Unsettle(seconds); return; }
            if (type == CtlFreeze) { Freeze(seconds); return; }
            Stun(seconds);
            if (!byAspect || Time.time >= stunUntil) return;
            // Petites étoiles jaunes au-dessus de la tête.
            Fx.Burst(Pos + Vector2.up * (halfH + 0.2f), StarColor, 3, 1.2f, 0.09f, 0.35f, 2f);
            Game.I.CombatSfx(Database.SfxStun, null, src);
        }

        /// Gelé : comme étourdi (ne bouge plus, ne frappe plus, annonce annulée), teinte bleu pâle, ne recule
        /// pas, et +20 % de dégâts subis pendant le gel (voir Game.AspectDamage).
        void Freeze(float seconds)
        {
            if (Time.time < colossusUntil) return;
            float until = Time.time + seconds;
            frozenUntil = Mathf.Max(frozenUntil, until);
            stunUntil = Mathf.Max(stunUntil, until);
            knock = Vector2.zero;
            Fx.Text(Pos, "Gelé", new Color(0.7f, 0.9f, 1f), Feel.TextSmall);
            Fx.Ring(Pos, 0.9f, new Color(0.7f, 0.9f, 1f, 0.5f), 0.3f);
            Game.I.CombatSfx(Database.SfxFreeze, null, null);
        }

        /// Ébranlé : +10 % de dégâts subis. Pas de cumul : on prolonge seulement.
        void Unsettle(float seconds)
        {
            if (Time.time >= shakenUntil) Fx.Text(Pos + Vector2.up * 0.3f, "Ébranlé", new Color(1f, 0.8f, 0.5f), Feel.TextSmall);
            shakenUntil = Mathf.Max(shakenUntil, Time.time + seconds);
        }

        // ------------------------------------------------------------------ coups reçus

        /// Bouclier des aspects (Voix de fer, Coupe pleine) : il absorbe avant le Bouclier de mana, expire seul,
        /// et ne déclenche pas l'onde du Bouclier de mana. Renvoie ce qu'il reste du coup.
        float AspWard(float dmg)
        {
            if (ward <= 0f) return dmg;
            if (Time.time >= wardUntil) { ward = 0f; return dmg; }
            float absorbed = Mathf.Min(ward, dmg);
            ward -= absorbed;
            return dmg - absorbed;
        }

        /// Dernière brume : un coup qui ferait passer le Voleur sous 30 % de ses PV ne le descend pas sous 1 PV
        /// (une fois toutes les 40 s). La suite (brume, écart, soin) se joue dans AspAfterHurt.
        float AspMistClamp(float dmg)
        {
            mistNow = false;
            if (aspect == null || cls == null || Time.time < mistReadyAt || !Asp("asp_derniere_brume")) return dmg;
            if (hp - dmg >= maxHp * Database.BrumeAt) return dmg;
            mistNow = true;
            return Mathf.Min(dmg, Mathf.Max(0f, hp - 1f));
        }

        /// Après un coup encaissé par un héros : Dernière brume, Écorce, Ronces de fer.
        void AspAfterHurt(float dmg, Actor src)
        {
            if (aspect == null || cls == null || hp <= 0f) return;
            float now = Time.time;
            if (mistNow)
            {
                mistNow = false;
                mistReadyAt = now + Database.BrumeCd;
                mistUntil = now + Database.BrumeTime;
                knock = Vector2.zero;
                Vector2 away = src != null ? Pos - src.Pos : -facing;
                if (away.sqrMagnitude < 0.0001f) away = Vector2.down;
                Vector2 from = Pos;
                transform.position = LandingSpot(from, away.normalized, Database.BrumeDist);
                Fx.Ring(from, 1f, new Color(0.8f, 0.85f, 1f, 0.5f), 0.4f);
                Fx.Text(Pos, "Dernière brume", new Color(0.8f, 0.85f, 1f), Feel.TextSmall);
                Heal(maxHp * aspV);
                return;
            }
            if (dmg >= maxHp * Database.EcorceAt && now >= barkReadyAt && Asp("asp_ecorce"))
            {
                // Le coup qui déclenche n'est pas réduit : la peau durcit pour les suivants.
                barkReadyAt = now + Database.EcorceCd;
                Guard(Database.EcorceTime, aspV);
                Fx.Ring(Pos, 1f, Faded(BarkFx, AspFx), 0.4f);
                Fx.Text(Pos + Vector2.up * 0.3f, "Écorce", new Color(0.85f, 0.65f, 0.4f), Feel.TextSmall);
            }
            if (now < provokeUntil && src != null && !src.dead && src.team == Team.Enemy && Asp("asp_ronces"))
            {
                // Dégâts renvoyés : une part de l'attaque de l'ennemi (Game.Damage compte en x l'attaque du héros).
                Fx.Text(src.Pos, "Ronces", new Color(0.8f, 0.85f, 0.9f), Feel.TextSmall);
                Game.I.Damage(this, src, src.atk * aspV / Mathf.Max(1f, atk), Database.SfxHit, true);
            }
        }

        /// Miroir de givre : le Bouclier de mana vient de casser. Les ennemis à 2 cases gèlent, l'Archimage
        /// recule de 3 cases à l'opposé du plus proche.
        void AspShieldBroken()
        {
            if (!Asp("asp_miroir")) return;
            var g = Game.I;
            var foes = g.Foes(this);
            Actor nearest = null;
            float bd = float.MaxValue;
            Vector2 c = Pos;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead) continue;
                float d = (f.Pos - c).magnitude;
                if (d < bd) { bd = d; nearest = f; }
                if (d <= Database.MiroirRadius) f.Control(this, CtlFreeze, aspV, 0.5f, true);
            }
            Fx.Ring(c, Database.MiroirRadius, Faded(new Color(0.7f, 0.9f, 1f, 0.6f), AspFx), 0.4f);
            if (nearest == null || bd > Database.MiroirRadius * 2f) return;
            Vector2 away = c - nearest.Pos;
            if (away.sqrMagnitude < 0.0001f) away = -facing;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.down;
            knock = Vector2.zero;
            transform.position = LandingSpot(c, away.normalized, Database.MiroirDist);
        }

        // ------------------------------------------------------------------ mobilités (Bond, Esquive, Pas de l'ombre)

        /// Dépose « count » zones au sol le long du trajet, du départ à l'arrivée (braises, sillage de lumière).
        void Trail(Vector2 from, Vector2 to, int count, float radius, float life, Color color, float dmgPerSec, float healPerSec)
        {
            count = Mathf.Max(1, count);
            for (int n = 0; n < count; n++)
            {
                Vector2 p = count == 1 ? to : Vector2.Lerp(from, to, n / (count - 1f));
                if (!World.Open(p)) continue;
                GroundArea.Spawn(this, p, radius, life, Faded(color, AspFx), dmgPerSec, healPerSec);
            }
        }

        /// Une mobilité vient d'aller de « from » à « to » : Vent de lande (vitesse, coup de base renforcé) ou
        /// Braises de sentier (traînée qui brûle).
        void AspMobility(Vector2 from, Vector2 to)
        {
            if (aspect == null) return;
            if (Asp("asp_vent_lande"))
            {
                hasteUntil = Time.time + Database.VentTime;
                hasteK = aspV;
                nextBasicBonus = Database.VentBasic;
                Fx.Ring(to, 0.8f, Faded(new Color(0.6f, 1f, 0.7f, 0.5f), AspFx), 0.3f);
            }
            else if (Asp("asp_braises"))
            {
                int count = Mathf.Min(Database.BraisesMax, Mathf.FloorToInt((to - from).magnitude / Database.BraisesStep) + 1);
                Trail(from, to, count, Database.BraisesRadius, Database.BraisesTime, EmberFx, aspV, 0f);
            }
        }

        /// Esquive : en plus des aspects communs de mobilité, le Repli de chasse (3 carreaux triples) et le
        /// Sillage de cierge (traînée qui soigne, une toutes les 6 s).
        void AspDodge(SkillDef s)
        {
            if (aspect == null) return;
            Vector2 from = Pos, to = from + dodgeDir * (DodgeSpeed * s.duration);
            AspMobility(from, to);
            if (Asp("asp_repli"))
            {
                volleyLeft = Database.RepliShots;
                volleyUntil = Time.time + Database.RepliTime;
            }
            else if (Asp("asp_sillage") && Time.time >= trailReadyAt)
            {
                trailReadyAt = Time.time + Database.SillageCd;
                Trail(from, to, 3, Database.SillageRadius, Database.SillageTime, CandleFx, 0f, aspV);
            }
        }

        /// Fin du Bond : aspects communs de mobilité, puis les Ricochets (2 rebonds tout seuls).
        void AspLeapLanded(SkillDef s, int idx, float power)
        {
            if (aspect == null || idx < 0 || dead) return;
            AspMobility(leapFrom, Pos);
            if (Asp("asp_ricochets")) StartCoroutine(RicochetRoutine(s, power * aspV, Step(idx, "bond", Database.SkillStep1)));
        }

        /// Ricochets : le Barbare rebondit vers l'ennemi vivant le plus proche (entre 0,8 et 3,5 cases), 2 fois.
        /// Chaque rebond est un vrai saut (intouchable) et finit par la même onde que le Bond, sans charge ni XP.
        /// Plus d'ennemi : la routine s'arrête. Un changement de carte la coupe (CancelMotion).
        IEnumerator RicochetRoutine(SkillDef s, float power, bool stuns)
        {
            var g = Game.I;
            for (int n = 0; n < Database.RicochetCount; n++)
            {
                Actor best = null;
                float bd = Database.RicochetMax;
                var foes = g.Foes(this);
                for (int k = 0; k < foes.Count; k++)
                {
                    var f = foes[k];
                    if (f == null || f.dead) continue;
                    float d = (f.Pos - Pos).magnitude;
                    if (d >= Database.RicochetMin && d <= bd) { bd = d; best = f; }
                }
                if (best == null || dead) yield break;
                Vector2 origin = Pos;
                Vector2 to = (best.Pos - origin) / bd;
                Vector2 land = LandingSpot(origin, to, Mathf.Max(0.3f, bd - s.landGap));
                facing = to;
                knock = Vector2.zero;
                leapFrom = origin;
                leapTo = land;
                ground = origin;
                leapK = 0f;
                leaping = true;
                if (shadow != null) shadow.enabled = true;
                float t = 0f;
                while (t < Database.RicochetAir)
                {
                    if (!Halted)
                    {
                        t += Time.deltaTime;
                        leapK = Mathf.Clamp01(t / Database.RicochetAir);
                        ground = Vector2.Lerp(leapFrom, leapTo, leapK);
                    }
                    yield return null;
                }
                EndLeap();
                LeapWave(s, power, stuns);
            }
        }

        /// Onde de choc d'un rebond : comme celle du Bond (dégâts, ralentissement, recul), à la puissance donnée.
        void LeapWave(SkillDef s, float power, bool stuns)
        {
            var g = Game.I;
            Vector2 c = Pos;
            g.CombatSfx(s.sfx, Database.SfxHit, this);
            var foes = g.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                Vector2 away = f.Pos - c;
                if (away.magnitude > s.radius) continue;
                g.Damage(this, f, power, Database.SfxHit, false, Feel.KindHeavy);
                if (f.dead || f.mob == null || f.mob.boss) continue;
                if (s.slow > 0f) f.Control(this, CtlSlow, s.slow);
                if (stuns) f.Control(this, CtlStun, Database.BondStun);
                if (f.mob.weight >= Database.TooHeavy || f.Rooted || Time.time < f.frozenUntil) continue;
                if (away.sqrMagnitude < 0.0001f) away = facing;
                f.knock = away.normalized * (s.knockback * KnockDecay);
            }
            punch = 0.1f;
            Fx.Ring(c, s.radius, DustColor, 0.3f);
            g.Shake(0.06f);
        }

        /// Pas de l'ombre : aspects communs de mobilité ; s'il a touché, l'Ombre chaînée rebondit sur 2 autres ennemis.
        void AspDash(Actor t, float power, int kind, bool hit)
        {
            if (aspect == null) return;
            AspMobility(aspFrom, Pos);
            if (hit && t != null && Asp("asp_ombre_chainee")) StartCoroutine(ShadowChain(t, power * aspV, kind));
        }

        /// Ombre chaînée : 2 sauts, chacun sur l'ennemi vivant pas encore frappé le plus proche (4 cases), dans
        /// son dos. Intouchable pendant la chaîne. Le « coup suivant critique » reste pour après le dernier saut.
        IEnumerator ShadowChain(Actor first, float power, int kind)
        {
            var g = Game.I;
            flurry = true;
            chainSeen.Clear();
            chainSeen.Add(first);
            for (int n = 0; n < Database.OmbreJumps; n++)
            {
                yield return Wait(Database.OmbreGap);
                Actor best = null;
                float bd = Database.OmbreRange;
                var foes = g.Foes(this);
                for (int k = 0; k < foes.Count; k++)
                {
                    var f = foes[k];
                    if (f == null || f.dead || chainSeen.Contains(f)) continue;
                    float d = (f.Pos - Pos).magnitude;
                    if (d <= bd) { bd = d; best = f; }
                }
                if (best == null) break;
                chainSeen.Add(best);
                Vector2 from = Pos;
                Vector2 to = best.Pos - from;
                if (to.sqrMagnitude < 0.01f) to = facing;
                to.Normalize();
                Vector2 behind = best.Pos + to * 0.8f;
                if (!World.Walkable(behind, BodyRadius)) behind = best.Pos - to * 0.8f;
                if (World.Walkable(behind, BodyRadius) && World.SameArea(from, behind)) transform.position = behind;
                Fx.Beam(from, Pos, 0.07f, Faded(new Color(0.6f, 0.5f, 0.85f, 0.7f), AspFx), 0.18f);
                nextCrit = false;
                g.Damage(this, best, power, cls.sfxImpact, false, kind);
            }
            chainSeen.Clear();
            flurry = false;
            nextCrit = true;
        }

        // ------------------------------------------------------------------ coup de base

        /// Vent de lande : le coup de base qui suit une mobilité frappe plus fort (une seule fois).
        float AspBasicBonus()
        {
            if (nextBasicBonus <= 0f) return 1f;
            float k = 1f + nextBasicBonus;
            nextBasicBonus = 0f;
            return k;
        }

        /// Repli de chasse : après une Esquive, le tir part par trois (le principal et deux à ±10°), chacun à
        /// une part des dégâts. Renvoie la puissance du tir principal.
        float AspVolley(Vector2 dir, float power)
        {
            if (volleyLeft <= 0 || Time.time > volleyUntil || !Asp("asp_repli")) return power;
            volleyLeft--;
            float each = power * aspV;
            Projectile.SpawnFree(this, Turn(dir, Database.RepliSpread), range, each, cls.color, cls.sfxImpact, -1, 0);
            Projectile.SpawnFree(this, Turn(dir, -Database.RepliSpread), range, each, cls.color, cls.sfxImpact, -1, 0);
            return each;
        }

        /// 3e coup du combo (mêlée) : l'Écu vagabond lance l'écu qui rebondit, l'Éventail lance 3 dagues.
        void AspHeavy(Actor t, Vector2 dir, float power)
        {
            if (aspect == null) return;
            if (Asp("asp_ecu_vagabond"))
            {
                Actor first = t != null && !t.dead ? t : Game.I.Nearest(this, Database.EcuRange);
                if (first != null)
                    ChainShot.Spawn(this, first, true, Database.EcuHits, Database.EcuRange, power * aspV, Faded(ShieldGold, AspFx), CtlSlow, Database.EcuSlow, true);
            }
            else if (Asp("asp_eventail"))
            {
                // La dague du milieu peut toucher la cible du coup ; les deux autres passent à côté d'elle.
                float each = power * aspV;
                Color c = Faded(DaggerFx, AspFx);
                Projectile.SpawnFreeAt(this, Pos, dir, Database.EventailRange, each, c, cls.sfxImpact, -1, Database.PierceAll, null);
                Projectile.SpawnFreeAt(this, Pos, Turn(dir, Database.EventailSpread), Database.EventailRange, each, c, cls.sfxImpact, -1, Database.PierceAll, t);
                Projectile.SpawnFreeAt(this, Pos, Turn(dir, -Database.EventailSpread), Database.EventailRange, each, c, cls.sfxImpact, -1, Database.PierceAll, t);
            }
        }

        /// Encrier sans fond : une Étincelle sur 4 qui touche rend des PM et éclate sur les voisins de la cible.
        void AspBasicLanded(int bi, Actor t, float hitPower)
        {
            if (aspect == null || bi < 0 || !Asp("asp_encrier") || cls.skills[bi].id != "etincelle") return;
            inkCount++;
            if (inkCount < Database.EncrierEvery) return;
            inkCount = 0;
            mp = Mathf.Min(maxMp, mp + aspV);
            Fx.Text(Pos, "+" + Mathf.RoundToInt(aspV) + " PM", SmallBlue, Feel.TextSmall);
            if (t == null) return;
            var g = Game.I;
            var foes = g.Foes(this);
            Vector2 c = t.Pos;
            float power = Power(bi) * hitPower * Database.EncrierShare;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f == t || f.dead || (f.Pos - c).magnitude > Database.EncrierRadius) continue;
                g.Damage(this, f, power);
            }
            Fx.Ring(c, Database.EncrierRadius, Faded(new Color(0.5f, 0.7f, 1f, 0.5f), AspFx), 0.25f);
        }

        /// Chapitre 1, Lanterne sourde : toutes les 6 s, le coup de base qui touche libère une onde de lumière au
        /// point d'impact (la cible, sinon devant le héros) : « aspV » de l'attaque aux ennemis à 2 cases, ébranlés
        /// 2 s (aussi les monstres ordinaires, sans étourdir). Un coup qui ne touche personne garde la charge
        /// (BasicLanded n'est appelé que si le coup a touché).
        void AspLanterne(Actor t)
        {
            if (aspect == null || !Asp("asp_lanterne_sourde") || Time.time < lanternReadyAt) return;
            lanternReadyAt = Time.time + Database.LanterneEvery;
            var g = Game.I;
            Vector2 c = t != null ? t.Pos : Pos + atkDir * 0.8f;
            var foes = g.Foes(this);
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead || (f.Pos - c).sqrMagnitude > Database.LanterneRadius * Database.LanterneRadius) continue;
                // Nature « explosion » : ne déclenche ni la Mèche ni une autre onde.
                g.Damage(this, f, aspV, Database.SfxHit, false, Feel.KindBlast);
                if (!f.dead) f.Unsettle(Database.LanterneShake);
            }
            Fx.Wave(c, Database.LanterneRadius, Faded(new Color(1f, 0.85f, 0.45f, 0.6f), AspFx), 0.4f);
            g.CombatSfx(Database.SfxLanterne, "mort_eclatement", this);
        }

        // ------------------------------------------------------------------ compétences

        /// Tourbillon : remise à zéro des compteurs de la Ronde gelée, lame et sillage bleu glace si elle est portée.
        void AspWhirlStart()
        {
            whirlWho.Clear();
            whirlN.Clear();
            bool ice = Asp("asp_ronde_gelee");
            if (blade != null) blade.color = ice ? IceBlade : BladeColor;
            if (trail != null) trail.color = ice ? IceTrail : TrailColor;
        }

        /// Un coup du Tourbillon vient de toucher « f ». Vertige : le dernier coup étourdit. Ronde gelée : le 2e
        /// coup sur le même ennemi le gèle.
        void AspWhirl(Actor f, bool last)
        {
            if (aspect == null || f == null || f.dead) return;
            if (last && Asp("asp_vertige")) f.Control(this, CtlStun, aspV, 0.5f, true);
            if (!Asp("asp_ronde_gelee")) return;
            int at = whirlWho.IndexOf(f);
            if (at < 0)
            {
                whirlWho.Add(f);
                whirlN.Add(1);
                return;
            }
            whirlN[at]++;
            if (whirlN[at] == 2) f.Control(this, CtlFreeze, aspV, 0.5f, true);
        }

        /// Grappin de veille : avant le Coup de justice, les ennemis proches de la cible sont tirés à 1 case devant
        /// le Templier, puis étourdis 0,5 s. Boss, Enracinés et monstres trop lourds : ébranlés à la place.
        void AspGrappin(Actor t)
        {
            if (t == null || !Asp("asp_grappin")) return;
            var g = Game.I;
            var foes = g.Foes(this);
            Vector2 to = t.Pos - Pos;
            if (to.sqrMagnitude < 0.0001f) to = facing;
            Vector2 dest = Pos + to.normalized * Database.GrappinGap;
            Vector2 center = t.Pos;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead || f.mob == null || (f.Pos - center).magnitude > aspV) continue;
                Fx.Beam(f.Pos, Pos, 0.07f, Faded(ChainGold, AspFx), 0.25f);
                if (f.mob.boss || f.Rooted || f.mob.weight >= Database.TooHeavy)
                {
                    f.Unsettle(Database.GrappinStun);
                    continue;
                }
                Vector2 pull = dest - f.Pos;
                // Une vitesse v fait parcourir v / KnockDecay case : on donne celle qui l'amène au point voulu.
                if (pull.sqrMagnitude > 0.04f) f.knock = pull * KnockDecay;
                f.Control(this, CtlStun, Database.GrappinStun, 0.5f, true);
            }
        }

        /// Après le coup d'une compétence de mêlée sur « t ». Plaie lente : Double frappe fait saigner 3 s.
        void AspStrike(SkillDef s, Actor t)
        {
            if (aspect == null || t == null || t.dead) return;
            if (s.id == "double_frappe" && Asp("asp_plaie"))
            {
                t.Burn(this, aspV / Database.PlaieTime, Database.PlaieTime);
                t.plaieUntil = Time.time + Database.PlaieTime;
                t.plaieSrc = this;
                Fx.Text(t.Pos, "Plaie", new Color(0.7f, 0.15f, 0.15f), Feel.TextSmall);
            }
        }

        /// Après un soin lancé sur « w » (« over » : la part du soin qui dépassait ses PV max). Cercle de cierges :
        /// la Prière laisse un cercle qui soigne. Coupe pleine : le trop-plein du Soin devient un bouclier.
        void AspHeal(SkillDef s, Actor w, float over)
        {
            if (aspect == null || w == null) return;
            if (s.id == "priere_lumiere" && Asp("asp_cierges"))
                GroundArea.Spawn(this, w.Pos, Database.CiergesRadius, Database.CiergesTime, Faded(CandleFx, AspFx), 0f, aspV);
            else if (s.id == "soin" && over > 0.5f && Asp("asp_coupe_pleine"))
            {
                float had = Time.time < w.wardUntil ? w.ward : 0f;
                w.ward = Mathf.Min(w.maxHp * aspV, had + over);
                w.wardUntil = Time.time + Database.CoupeTime;
                Fx.Text(w.Pos + Vector2.up * 0.3f, "Bouclier", new Color(0.85f, 0.9f, 1f), Feel.TextSmall);
                Fx.Ring(w.Pos, 0.9f, Faded(SteelFx, AspFx), 0.4f);
            }
        }

        /// Voix de fer : le Cri de guerre pose un bouclier sur chaque héros debout (10 s).
        void AspCri()
        {
            if (!Asp("asp_voix_fer")) return;
            var party = Game.I.party;
            for (int k = 0; k < party.Count; k++)
            {
                var p = party[k];
                if (p == null || p.dead) continue;
                float had = Time.time < p.wardUntil ? p.ward : 0f;
                p.ward = Mathf.Max(had, p.maxHp * aspV);
                p.wardUntil = Time.time + Database.VoixFerTime;
                Fx.Ring(p.Pos, 1f, Faded(SteelFx, AspFx), 0.5f);
            }
        }

        /// Contagion : la Faiblesse retient qui l'a posée (elle sautera sur un voisin si sa cible meurt).
        void AspDebuff(Actor t)
        {
            if (t == null || !Asp("asp_contagion")) return;
            var foes = Game.I.Foes(this);
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                // La cible et les voisins exposés par le palier 5 portent la même heure de fin.
                if (f == null || f.dead || !Mathf.Approximately(f.vulnUntil, t.vulnUntil)) continue;
                f.vulnSrc = this;
                f.vulnJumps = 0;
            }
        }

        /// Économe : chaque compétence lancée rend une part de son coût en PM.
        void AspSpent(float cost)
        {
            if (cost > 0f && Asp("asp_econome")) mp = Mathf.Min(maxMp, mp + cost * aspV);
        }

        /// Un projectile de compétence a touché « t » en « at ». Carreau fendu : le Tir perforant éclate en 3
        /// éclats au-delà de la cible. Prisme : la Lumière sacrée rebondit sur 2 autres ennemis.
        void AspProjectile(int i, SkillDef s, Actor t, Vector2 at)
        {
            if (aspect == null) return;
            if (s.id == "tir_perforant" && Asp("asp_carreau_fendu"))
            {
                Vector2 dir = at - Pos;
                if (dir.sqrMagnitude < 0.0001f) dir = facing.sqrMagnitude > 0.0001f ? facing : Vector2.down;
                dir.Normalize();
                Vector2 origin = at + dir * Database.FenduAhead;
                float each = Power(i) * aspV;
                Color c = Faded(Color.Lerp(cls.color, Color.white, 0.5f), AspFx);
                for (int n = -1; n <= 1; n++)
                    Projectile.SpawnFreeAt(this, origin, Turn(dir, n * Database.FenduSpread), Database.FenduRange, each, c, cls.sfxImpact, -1, 0, t);
            }
            else if (s.id == "lumiere_sacree" && t != null && Asp("asp_prisme"))
                ChainShot.Spawn(this, t, false, Database.PrismeHits, Database.PrismeRange, Power(i) * aspV, Faded(PrismFx, AspFx), -1, 0f, false);
        }

        /// Tempête blanche : la Pluie de givre reste 3 s et frappe 4 fois au même endroit (0 ; 0,75 ; 1,5 ;
        /// 2,25 s), en ralentissant de moitié. Le palier 5 (gel à la 2e pluie) ne compte que la première frappe.
        IEnumerator StormRoutine(SkillDef s, int idx, Vector2 center, bool step1)
        {
            var g = Game.I;
            string map = g.mapId;
            float mult = (s.power > 0f ? Power(idx) / s.power : 1f) * aspV;
            // La zone bleue qui reste : une zone au sol sans effet propre, le temps des 4 frappes.
            GroundArea.Spawn(this, center, s.radius, Database.TempeteEvery * Database.TempeteHits, Faded(FrostFx, AspFx), 0f);
            int best = 0;
            for (int n = 0; n < Database.TempeteHits; n++)
            {
                if (n > 0) yield return Wait(Database.TempeteEvery);
                if (dead || g.mapId != map) yield break;
                var foes = g.Foes(this);
                int hits = 0;
                for (int k = 0; k < foes.Count; k++)
                {
                    var f = foes[k];
                    if (f == null || f.dead || (f.Pos - center).magnitude > s.radius) continue;
                    if (g.Damage(this, f, mult) > 0f) hits++;
                    if (f.dead) continue;
                    f.Control(this, CtlSlow, Database.TempeteSlowTime, Database.TempeteSlowK);
                    if (n > 0 || !step1 || f.mob == null || f.mob.boss) continue;
                    if (Time.time - f.frostAt < Database.GivreMemory)
                    {
                        f.Control(this, CtlFreeze, Database.GivreFreeze);
                        f.frostAt = -100f;
                    }
                    else f.frostAt = Time.time;
                }
                Fx.Ring(center, s.radius, new Color(0.6f, 0.85f, 1f, 0.45f * AspFx), 0.4f);
                if (hits > best) best = hits;
            }
            AwardUse(idx, best, false);
        }
    }

    /// Tir qui rebondit d'ennemi en ennemi, tous différents : l'écu du Templier (Écu vagabond), la lumière du
    /// Prêtre (Prisme). Il s'arrête quand il a touché assez d'ennemis ou qu'il n'en reste aucun à portée.
    public class ChainShot : MonoBehaviour
    {
        Actor src, tgt;
        int left, ctl;
        float range, mult, ctlTime;
        bool spin;
        Color tone;
        string map;
        readonly List<Actor> seen = new List<Actor>();

        /// « hitFirst » : le tir part du lanceur et frappe d'abord « first » (écu) ; sinon il part de « first »,
        /// déjà touché, vers les autres (Prisme). « hits » : ennemis à frapper. « ctl » : contrôle posé à chaque
        /// rebond (Actor.Ctl…, -1 = aucun) pendant « ctlTime » secondes. « spin » : disque qui tourne (l'écu).
        public static void Spawn(Actor src, Actor first, bool hitFirst, int hits, float range, float mult, Color color, int ctl, float ctlTime, bool spin)
        {
            var g = Game.I;
            if (g == null || src == null || first == null || hits <= 0) return;
            var go = new GameObject("tir en chaine");
            go.transform.position = hitFirst ? src.Pos : first.Pos;
            go.transform.localScale = spin ? new Vector3(0.55f, 0.3f, 1f) : Vector3.one * 0.3f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_projectile", Shape.Disc, Color.white, false);
            sr.color = color;
            sr.sortingOrder = 5500;
            var c = go.AddComponent<ChainShot>();
            c.src = src;
            c.left = hits;
            c.range = range;
            c.mult = mult;
            c.ctl = ctl;
            c.ctlTime = ctlTime;
            c.spin = spin;
            c.tone = color;
            c.map = g.mapId;
            if (hitFirst) c.tgt = first;
            else
            {
                c.seen.Add(first);
                c.tgt = c.Next(first.Pos);
            }
        }

        /// Ennemi vivant pas encore touché le plus proche de « from », à portée de rebond.
        Actor Next(Vector2 from)
        {
            var foes = Game.I.Foes(src);
            Actor best = null;
            float bd = range;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead || seen.Contains(f)) continue;
                float d = (f.Pos - from).magnitude;
                if (d <= bd) { bd = d; best = f; }
            }
            return best;
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal || Time.time < g.freezeUntil) return;
            Vector2 pos = transform.position;
            if (tgt == null || tgt.dead)
            {
                tgt = Next(pos);
                if (tgt == null) { Destroy(gameObject); return; }
            }
            if (spin) transform.Rotate(0f, 0f, 900f * Time.deltaTime);
            Vector2 to = tgt.Pos - pos;
            float step = Database.ChainSpeed * Time.deltaTime;
            if (to.magnitude > step + 0.2f)
            {
                transform.position = pos + to.normalized * step;
                return;
            }
            var hit = tgt;
            seen.Add(hit);
            pos = hit.Pos;
            transform.position = pos;
            g.Damage(src, hit, mult, src.cls != null ? src.cls.sfxImpact : Database.SfxHit, false, Feel.KindShot);
            if (ctl >= 0 && !hit.dead) hit.Control(src, ctl, ctlTime, 0.5f, true);
            Fx.Ring(pos, 0.6f, new Color(tone.r, tone.g, tone.b, tone.a * 0.5f), 0.2f);
            left--;
            tgt = left > 0 ? Next(pos) : null;
            if (tgt == null) Destroy(gameObject);
        }
    }
}
