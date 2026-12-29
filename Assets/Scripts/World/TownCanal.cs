using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 城鎮裡的兩條運河（廣場東西兩側、南北向），各有一座石橋讓東西向的出城路通過。
    /// 還沒有運河、拱橋的模型，先用方塊拼：地面挖空成下陷的水道（深青色水面、濕石內壁、矮石緣），厚石橋＋拱洞陰影＋橋欄。
    /// 佔地加進 TownBuilder.Footprints（之後統一變成擋路區塊），所以只能從橋上過河。
    /// </summary>
    public static class TownCanal
    {
        public const float CenterX = 19.5f;               // 運河中心 x = ±19.5
        public const float HalfWidth = 1.7f;              // 水面半寬（寬 3.4 公尺）
        public const float Curb = 0.45f;                  // 護岸寬度
        public const float ZMin = -12f, ZMax = 20f;       // 南北兩端（避開四個角落的長房子）
        public const float BridgeZ = 4f, BridgeHalf = 2.5f;   // 橋在東西出城路上（城門 z = 4），寬 5 公尺
        public const float WaterY = -0.5f;                // 水面比地面低 0.5 公尺（地面在水道的位置挖空）
        public const float PitDepth = 0.9f;               // 內壁往下的深度（水面以下看不到，留一點避免露縫）
        const float Wall = 0.3f;                          // 內壁厚度（藏在地面下，只看得到朝水的那一面）
        static readonly Color Stone = new Color(0.66f, 0.62f, 0.55f);
        static readonly Color StoneDark = new Color(0.50f, 0.47f, 0.42f);
        static readonly Color WetStone = new Color(0.36f, 0.34f, 0.31f);      // 水道內壁：深色濕石
        static readonly Color BridgeStone = new Color(0.58f, 0.52f, 0.45f);   // 橋身：暖色石，跟地面分得開
        static readonly Color ArchShadow = new Color(0.10f, 0.12f, 0.13f);    // 橋兩側水面上方的拱洞陰影

        /// <summary>
        /// 地面要挖空的範圍（水面，x = 寬、y = z 方向）：每條運河被橋分成南北兩段，橋下的地面保留。
        /// 沒有城鎮、或找不到城鎮素材（城鎮會退回簡易版，沒有運河）時回傳空的清單。
        /// </summary>
        public static List<Rect> Holes()
        {
            var list = new List<Rect>();
            if (!TownLayout.Enabled || Resources.Load<Texture2D>("Town/colormap") == null) return list;
            foreach (float sx in new[] { -1f, 1f })
            {
                float x0 = sx * CenterX - HalfWidth;
                list.Add(new Rect(x0, ZMin, HalfWidth * 2f, BridgeZ - BridgeHalf - ZMin));
                list.Add(new Rect(x0, BridgeZ + BridgeHalf, HalfWidth * 2f, ZMax - (BridgeZ + BridgeHalf)));
            }
            return list;
        }

        public static void Build(Transform root)
        {
            // 半徑很大 = 整條都是深水色（運河兩邊是護岸，不需要淺灘）
            var wm = EnvironmentArt.WaterMaterial("Canal", new Color(0.24f, 0.44f, 0.46f), new Color(0.12f, 0.28f, 0.32f),
                0f, new Vector3(0f, 0f, BridgeZ), 1000f, 0f, 1f, 0.1f, 0.5f);
            if (wm != null)
            {
                // 水道在兩岸之間，反射不到整片藍天：天空色調暗，水看起來比較深
                wm.SetColor("_SkyTop", new Color(0.30f, 0.42f, 0.44f));
                wm.SetColor("_SkyHorizon", new Color(0.46f, 0.47f, 0.42f));
            }
            float len = ZMax - ZMin, cz = (ZMin + ZMax) * 0.5f;
            float span = (HalfWidth + Curb) * 2f;          // 橋的長度 = 兩邊護岸外緣（橋欄、石柱不會凸出擋路區塊）
            float bLen = BridgeHalf * 2f + 0.6f;           // 橋身比橋面寬 0.6，蓋住水道切口，橋欄站在多出來的地方
            float deckTop = 0.1f;                          // 橋面高度

            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * CenterX;

                // 水面（在地面下 0.5 公尺）
                var water = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, WaterY, cz), new Vector3(HalfWidth * 2f, 0.02f, len), new Color(0.16f, 0.34f, 0.36f));
                if (wm != null) water.GetComponent<Renderer>().sharedMaterial = wm;

                // 兩側：內壁（地面下）＋矮石緣（地面上，橋的位置斷開）
                foreach (float side in new[] { -1f, 1f })
                {
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x + side * (HalfWidth + Wall * 0.5f), -PitDepth * 0.5f - 0.01f, cz),
                        new Vector3(Wall, PitDepth, len + Wall * 2f), WetStone);
                    float cx = x + side * (HalfWidth + Curb * 0.5f);
                    CurbSegment(root, cx, ZMin - Curb, BridgeZ - BridgeHalf);
                    CurbSegment(root, cx, BridgeZ + BridgeHalf, ZMax + Curb);
                }
                // 南北兩端：內壁＋石緣
                foreach (float end in new[] { -1f, 1f })
                {
                    float edge = end < 0f ? ZMin : ZMax;
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, -PitDepth * 0.5f - 0.01f, edge + end * Wall * 0.5f),
                        new Vector3(HalfWidth * 2f, PitDepth, Wall), WetStone);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 0.06f, edge + end * Curb * 0.5f), new Vector3(HalfWidth * 2f, 0.12f, Curb), Stone);
                }

                // 石橋：厚橋身（水面 → 橋面），兩側水面上方的拱洞陰影
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, (WaterY + deckTop) * 0.5f, BridgeZ),
                    new Vector3(span, deckTop - WaterY, bLen), BridgeStone);
                foreach (float side in new[] { -1f, 1f })
                {
                    float fz = BridgeZ + side * (bLen * 0.5f + 0.01f);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, WaterY + 0.17f, fz), new Vector3(HalfWidth * 1.5f, 0.3f, 0.02f), ArchShadow);

                    // 橋欄（0.9 公尺）＋欄杆頂＋兩端石柱，站在橋身多出來的那一截上（落在運河的擋路區塊裡）
                    float z = BridgeZ + side * (bLen * 0.5f - 0.15f);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, deckTop + 0.45f, z), new Vector3(span, 0.9f, 0.3f), BridgeStone);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, deckTop + 0.94f, z), new Vector3(span, 0.08f, 0.38f), StoneDark);   // 欄杆頂
                    foreach (float end in new[] { -1f, 1f })
                        WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x + end * (span * 0.5f - 0.225f), deckTop + 0.55f, z), new Vector3(0.45f, 1.1f, 0.3f), StoneDark);
                }

                // 佔地：橋的南北兩段運河（橋欄在 z = 1.2～1.5、6.5～6.8，在這兩段裡面）
                AddFootprint(x, ZMin - Curb, BridgeZ - BridgeHalf);
                AddFootprint(x, BridgeZ + BridgeHalf, ZMax + Curb);
            }
        }

        static void CurbSegment(Transform root, float x, float z0, float z1)
        {
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 0.06f, (z0 + z1) * 0.5f), new Vector3(Curb, 0.12f, z1 - z0), Stone);   // 矮石緣
        }

        static void AddFootprint(float x, float z0, float z1)
        {
            double hx = HalfWidth + Curb, hz = (z1 - z0) * 0.5;
            TownBuilder.Footprints.Add(new TownFootprint { x = x, z = (z0 + z1) * 0.5, yaw = 0, hx = hx, hz = hz, radius = System.Math.Sqrt(hx * hx + hz * hz) + 0.5 });
        }
    }
}
