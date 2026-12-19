using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.15d : suite de Hud.cs pour la montée en puissance (specs/retours-0.15c.md, R2). Retour iPhone : « je
    /// ne sais pas si mon personnage devient plus fort en montant de niveau, rien ne l'indique ».
    /// 1) Bandeau de niveau : à chaque montée, en haut au centre (sous la barre de boss s'il y en a une), ce que
    ///    chaque héros vient de gagner : « Kael, niveau 6 : Vie +16 · Attaque +3 · Défense +1 · Magie +3 ».
    ///    Il attend la fin d'un dialogue (une quête rendue fait souvent monter de niveau) et ne compte son temps
    ///    que quand il est visible.
    /// 2) Détail des caractéristiques dans l'écran Sac : toucher les chiffres sous le héros ouvre un tableau
    ///    base / niveau / équipement / total, avec ce que donne chaque niveau à cette classe. Toucher le tableau
    ///    le ferme. Les chiffres viennent des vraies règles (Actor.Recompute : base de la classe + gain par
    ///    niveau x (niveau - 1) + équipement).
    public partial class Hud
    {
        // --- Réglages
        const float LvlLife = 4.5f;                 // durée du bandeau (secondes visibles)
        const float LvlFade = 0.6f;                 // fondu de sortie
        const float LvlRow = 24f;                   // hauteur d'une ligne du bandeau
        const float LvlWidthMax = 440f;             // largeur au plus
        const float DetailRow = 20f;                // tableau du Sac : hauteur d'une ligne

        // --- Bandeau de niveau : une ligne par héros (le groupe a 3 héros au plus)
        readonly string[] lvlWho = new string[3], lvlLong = new string[3], lvlShort = new string[3];
        int lvlCount;
        float lvlLeft;
        bool topBarShown;                           // une barre de boss ou d'élite est dessinée en haut à cette image
        static readonly GUIContent lvlMeasure = new GUIContent();

        // --- Tableau du Sac
        bool statDetail;
        readonly string[] dtlCells = new string[20];        // 4 lignes x 5 colonnes (nom, base, niveau, équip., total)
        string dtlPerLevel = "";
        static readonly string[] DetailHead = { "", "Base", "Niveau", "Équip.", "Total" };

        /// Appelé par Game.GainXp après une montée de niveau : « who » = nom du héros, gains de la montée
        /// (plusieurs niveaux d'un coup : la somme). Un héros déjà dans le bandeau y est mis à jour.
        public void LevelUp(string who, int level, int dHp, int dAtk, int dDef, int dMp)
        {
            int i = 0;
            while (i < lvlCount && lvlWho[i] != who) i++;
            if (i == lvlCount)
            {
                if (lvlCount == lvlWho.Length)
                {
                    // Plein : la plus ancienne ligne laisse sa place.
                    for (int k = 1; k < lvlCount; k++) { lvlWho[k - 1] = lvlWho[k]; lvlLong[k - 1] = lvlLong[k]; lvlShort[k - 1] = lvlShort[k]; }
                    i = lvlCount - 1;
                }
                else lvlCount++;
            }
            lvlWho[i] = who;
            lvlLong[i] = who + ", niveau " + level + " :  Vie +" + dHp + " · Attaque +" + dAtk + " · Défense +" + dDef + " · Magie +" + dMp;
            lvlShort[i] = who + " niv. " + level + " :  PV +" + dHp + " · Att +" + dAtk + " · Déf +" + dDef + " · Mag +" + dMp;
            lvlLeft = LvlLife;
        }

        /// Bandeau de niveau, en haut au centre, entre les portraits et les icônes (comme la barre de boss).
        /// Appelé par DrawHud après la barre de boss, seulement hors dialogue.
        void DrawLevelBanner()
        {
            if (lvlCount == 0) return;
            lvlLeft -= Time.unscaledDeltaTime;
            if (lvlLeft <= 0f) { lvlCount = 0; return; }
            float x0 = rPortrait[2].xMax + 12f, x1 = rIcon[0].x - 12f;
            float w = Mathf.Clamp(x1 - x0, 160f, LvlWidthMax);
            float cx = Mathf.Clamp(vw * 0.5f, x0 + w * 0.5f, Mathf.Max(x0 + w * 0.5f, x1 - w * 0.5f));
            float y = topBarShown ? 58f : 8f;
            float h = LvlRow * (lvlCount + 1) + 8f;
            var r = new Rect(cx - w * 0.5f, y, w, h);
            float a = Mathf.Clamp01(lvlLeft / LvlFade);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f * a);
            Box(r, bxDark);
            GUI.color = new Color(1f, 1f, 1f, a);
            Box(r, bxGold);
            var oldAlign = sTiny.alignment;
            sTiny.alignment = TextAnchor.MiddleCenter;
            GUI.color = new Color(Gold.r, Gold.g, Gold.b, a);
            Shadow(new Rect(r.x, r.y + 4f, r.width, LvlRow), "Plus fort !", sTiny);
            GUI.color = new Color(1f, 1f, 1f, a);
            for (int i = 0; i < lvlCount; i++)
            {
                // Forme longue si elle tient dans la largeur, sinon la courte (« PV +16 · Att +3… », écran 4:3).
                lvlMeasure.text = lvlLong[i];
                string t = sTiny.CalcSize(lvlMeasure).x <= r.width - 12f ? lvlLong[i] : lvlShort[i];
                Shadow(new Rect(r.x + 6f, r.y + 4f + LvlRow * (i + 1), r.width - 12f, LvlRow), t, sTiny);
            }
            sTiny.alignment = oldAlign;
            GUI.color = old;
        }

        /// Refait les textes du tableau du Sac (appelé par BuildCharTexts, seulement quand un chiffre a changé).
        void BuildDetailTexts(Actor h)
        {
            var c = h.cls;
            if (c == null) return;
            int l = h.level - 1;
            DetailRow4(0, "Vie", c.hp, c.hpLv * l, h.gearHp, h.maxHp);
            DetailRow4(1, "Attaque", c.atk, c.atkLv * l, h.gearAtk, h.atk);
            DetailRow4(2, "Défense", c.def, c.defLv * l, h.gearDef, h.def);
            DetailRow4(3, "Magie", c.mp, c.mpLv * l, h.gearMp, h.maxMp);
            dtlPerLevel = "Chaque niveau : Vie +" + LvNum(c.hpLv) + ", Attaque +" + LvNum(c.atkLv) + ", Défense +" + LvNum(c.defLv) + ", Magie +" + LvNum(c.mpLv);
        }

        void DetailRow4(int row, string name, float b, float lv, float gear, float total)
        {
            int k = row * 5;
            int bi = Mathf.RoundToInt(b);
            dtlCells[k] = name;
            dtlCells[k + 1] = bi.ToString();
            // La part du niveau : arrondie comme le jeu arrondit le total (base + niveau), pour que les colonnes
            // tombent juste.
            dtlCells[k + 2] = "+" + (Mathf.RoundToInt(b + lv) - bi);
            dtlCells[k + 3] = gear > 0.0001f ? "+" + Mathf.RoundToInt(gear) : "—";
            dtlCells[k + 4] = Mathf.RoundToInt(total).ToString();
        }

        /// 2,6 -> « 2,6 » ; 16 -> « 16 ».
        static string LvNum(float v)
        {
            float r = Mathf.Round(v * 10f) / 10f;
            return Mathf.Approximately(r, Mathf.Round(r)) ? Mathf.RoundToInt(r).ToString() : r.ToString("0.0").Replace('.', ',');
        }

        /// Rectangle du tableau du Sac : il monte depuis le bas de la colonne du héros, par-dessus le bas de ses cases.
        static Rect DetailRect(Rect doll)
        {
            float hgt = DetailRow * 6f + 12f;
            return new Rect(doll.x, doll.yMax - hgt, doll.width, hgt);
        }

        /// Toucher : les chiffres ouvrent le tableau, le tableau se ferme quand on le touche. Appelé au début de
        /// DrawBagDoll, avant les cases (un toucher ne sert qu'une fois : Tap).
        void DetailTaps(Rect doll, float statsY)
        {
            if (statDetail) { if (Tap(DetailRect(doll))) statDetail = false; }
            else if (Tap(new Rect(doll.x, statsY - 4f, doll.width, DollStatsH + 4f))) statDetail = true;
        }

        /// Tableau base / niveau / équipement / total, dessiné à la fin de DrawBagDoll (par-dessus).
        void DrawStatDetail(Rect doll)
        {
            if (!statDetail) return;
            var r = DetailRect(doll);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.96f);
            Box(r, bxDark);
            GUI.color = Color.white;
            Box(r, bxGold);
            float x = r.x + 8f, w = r.width - 16f;
            float nameW = w * 0.28f, colW = (w - nameW) / 4f;
            var oldAlign = sWLine.alignment;
            float y = r.y + 6f;
            for (int row = -1; row < 4; row++)
            {
                for (int col = 0; col < 5; col++)
                {
                    string t = row < 0 ? DetailHead[col] : dtlCells[row * 5 + col];
                    if (string.IsNullOrEmpty(t)) continue;
                    var cell = col == 0 ? new Rect(x, y, nameW, DetailRow) : new Rect(x + nameW + colW * (col - 1), y, colW, DetailRow);
                    sWLine.alignment = col == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                    // En-tête et noms en gris, part du niveau en doré, équipement en vert, total en blanc.
                    if (row < 0 || col == 0) GUI.color = Dim;
                    else if (col == 2) GUI.color = Gold;
                    else if (col == 3) GUI.color = Good;
                    else GUI.color = Color.white;
                    GUI.Label(cell, t, sWLine);
                }
                y += DetailRow;
            }
            int oldSize = sWLine.fontSize;
            sWLine.fontSize = 12;
            sWLine.alignment = TextAnchor.MiddleCenter;
            GUI.color = Dim;
            GUI.Label(new Rect(x, y, w, DetailRow), dtlPerLevel, sWLine);
            sWLine.fontSize = oldSize;
            sWLine.alignment = oldAlign;
            GUI.color = old;
        }
    }
}
