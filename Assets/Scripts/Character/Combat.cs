using UnityEngine;

namespace AstralJourney
{
    /// <summary>傷害與命中計算（簡化的公式）</summary>
    public static class Combat
    {
        public static readonly Color DmgToMonster = Color.white;
        public static readonly Color DmgToPlayer = new Color(1f, 0.35f, 0.35f);
        public static readonly Color CritColor = new Color(1f, 0.85f, 0.2f);
        public static readonly Color HealColor = new Color(0.4f, 1f, 0.4f);

        public static void PlayerHitMonster(PlayerController p, Monster m, float multiplier, int hitBonus, bool canCrit, Element e = Element.None)
        {
            if (m == null || m.IsDead) return;
            var s = p.stats;
            var d = m.data;

            bool crit = canCrit && Random.value * 100f < s.Crit;
            if (!crit)
            {
                float hitRate = Mathf.Clamp(80f + s.Hit + hitBonus - d.flee, 5f, 100f);
                if (Random.value * 100f >= hitRate)
                {
                    FloatingText.Spawn(m.HeadPos, "Miss", new Color(0.8f, 0.8f, 1f));
                    m.Aggro();
                    return;
                }
            }

            float raw = s.Atk * Random.Range(0.9f, 1.1f) * multiplier * ElemMult(m, e);
            if (crit) raw *= 1.4f + s.equipCritDmg / 100f;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(raw - (crit ? 0 : m.Def)));
            HitFrom.Hit(p, m, dmg, crit);
            p.LifeSteal(dmg);   // 吸血鬼之牙、終極武器
        }

        /// <summary>動作模式的普攻／重斬：打得到就有傷害（不擲命中），保留爆擊</summary>
        public static void PlayerActionHit(PlayerController p, Monster m, float multiplier, Element e = Element.None)
        {
            if (m == null || m.IsDead) return;
            var s = p.stats;
            bool crit = Random.value * 100f < s.Crit;
            float raw = s.Atk * Random.Range(0.9f, 1.1f) * multiplier * ElemMult(m, e);
            if (crit) raw *= 1.4f + s.equipCritDmg / 100f;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(raw - (crit ? 0 : m.Def)));
            HitFrom.Hit(p, m, dmg, crit);
            p.LifeSteal(dmg);   // 吸血鬼之牙、終極武器
        }

        /// <summary>魔力 = MATK + 等級×2 + 10（INT 很低時也打得動，INT 越高越痛）</summary>
        public static int MagicPower(CharacterStats s) { return s.Matk + s.baseLevel * 2 + 10; }

        /// <summary>屬性倍率；剋的時候頭上跳「弱點!」，被剋跳「抵抗」</summary>
        static float ElemMult(Monster m, Element e)
        {
            float k = Elements.Mult(e, Elements.Of(m.data));
            if (k > 1f) FloatingText.Spawn(m.HeadPos + Vector3.up * 0.45f, "弱點!", new Color(1f, 0.6f, 0.15f));
            else if (k < 1f) FloatingText.Spawn(m.HeadPos + Vector3.up * 0.45f, "抵抗", new Color(0.7f, 0.72f, 0.78f));
            return k;
        }

        /// <summary>魔法傷害：一定命中、不會爆擊，只扣怪物一半 DEF</summary>
        public static void PlayerMagicHitMonster(PlayerController p, Monster m, float multiplier, Element e = Element.None)
        {
            if (m == null || m.IsDead) return;
            float raw = MagicPower(p.stats) * Random.Range(0.9f, 1.1f) * multiplier * ElemMult(m, e);
            int dmg = Mathf.Max(1, Mathf.RoundToInt(raw - m.Def * 0.5f));
            HitFrom.Hit(p, m, dmg, false);
        }

        /// <summary>動作模式：怪物的攻擊不擲命中；玩家翻滾無敵中就「閃避」</summary>
        public static void MonsterActionHitPlayer(Monster m, PlayerController p, float mult = 1f)
        {
            if (p == null || p.IsDead) return;
            if (p.Invulnerable)
            {
                if (!p.TryPerfect()) FloatingText.Spawn(p.HeadPos, "閃避!", new Color(0.6f, 1f, 1f));   // 最後一刻才翻 = 完美閃避（PlayerFeel.cs）
                return;
            }
            float raw = m.data.atk * Random.Range(0.8f, 1.2f) * mult * p.ResistMult(Elements.Of(m.data));   // 護符、不滅聖鎧：屬性抗性
            int dmg = Mathf.Max(1, Mathf.RoundToInt(raw - p.stats.Def));
            int before = p.stats.hp;
            p.TakeDamage(dmg);
            if (p.stats.hp < before) p.PushedFrom(m.transform.position);
        }

        public static void MonsterHitPlayer(Monster m, PlayerController p)
        {
            if (p == null || p.IsDead) return;
            var s = p.stats;

            // 完全迴避（LUK）
            if (Random.value * 100f < s.PerfectDodge)
            {
                FloatingText.Spawn(p.HeadPos, "Lucky!", new Color(0.6f, 1f, 1f));
                return;
            }
            float hitRate = Mathf.Clamp(80f + m.data.hit - s.Flee, 5f, 95f);
            if (Random.value * 100f >= hitRate)
            {
                FloatingText.Spawn(p.HeadPos, "Miss", new Color(0.8f, 0.8f, 1f));
                return;
            }
            float raw = m.data.atk * Random.Range(0.8f, 1.2f) * p.ResistMult(Elements.Of(m.data));   // 屬性抗性
            int dmg = Mathf.Max(1, Mathf.RoundToInt(raw - s.Def));
            p.TakeDamage(dmg);
        }
    }
}
