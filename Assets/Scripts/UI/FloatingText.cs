using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>傷害數字、Miss、LEVEL UP 等浮動文字（由 GameUI 繪製）。</summary>
    public static class FloatingText
    {
        public class Entry
        {
            public Vector3 worldPos;
            public string text;
            public Color color;
            public float t;
            public float duration;
            public bool big;
            public float offsetX;
        }

        public static readonly List<Entry> Entries = new List<Entry>();

        public static void Spawn(Vector3 worldPos, string text, Color color, bool big = false)
        {
            Entries.Add(new Entry
            {
                worldPos = worldPos,
                text = text,
                color = color,
                duration = big ? 1.6f : 1.0f,
                big = big,
                offsetX = Random.Range(-12f, 12f)
            });
        }

        public static void Tick(float dt)
        {
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                Entries[i].t += dt;
                if (Entries[i].t >= Entries[i].duration) Entries.RemoveAt(i);
            }
        }
    }
}
