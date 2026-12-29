using System;
using System.Collections.Generic;

namespace AstralJourney
{
    /// <summary>
    /// 城鎮配置（純 C#，不依賴 Unity，讓外部預覽工具也能用同一份程式）。
    /// 使用 Kenney Fantasy Town Kit（CC0）的模組零件：每個零件 1x1 格，牆在格子的一邊。
    /// 座標是 Unity 世界座標（公尺），yaw 是繞 Y 軸順時針角度（Unity 規則）。
    /// 牆零件在未旋轉時位於格子的 -X 邊（WallSide），屋頂斜面的屋脊在 -X 邊。
    /// </summary>
    public class TownPiece
    {
        public string piece;
        public double x, y, z, yaw, scale;
        public TownPiece(string piece, double x, double y, double z, double yaw, double scale)
        { this.piece = piece; this.x = x; this.y = y; this.z = z; this.yaw = yaw; this.scale = scale; }
    }

    /// <summary>房子佔地：中心、朝向 yaw、半長 hx（沿房子長邊）、半深 hz、外接圓半徑</summary>
    public class TownFootprint { public double x, z, yaw, hx, hz, radius; }

    public static class TownLayout
    {
        public const double Cell = 4.0;                       // 一格 = 4 公尺（門要比角色高）
        /// <summary>未旋轉時牆在哪個方向（Unity 匯入後 X 軸相反 → -X）</summary>
        public static double WallDirX = -1;

        public static string RoofEndA = "roof-left", RoofEndB = "roof-right";

        static double Rad(double d) { return d * Math.PI / 180.0; }

        /// <summary>把局部座標 (lx, lz) 依房子朝向 yaw 轉到世界座標</summary>
        static void Rot(double yaw, double lx, double lz, out double wx, out double wz)
        {
            double r = Rad(yaw), c = Math.Cos(r), s = Math.Sin(r);
            wx = lx * c + lz * s;
            wz = -lx * s + lz * c;
        }

        /// <summary>讓「未旋轉時朝 WallDirX 方向的牆」轉到朝向 (dx, dz) 需要的 yaw</summary>
        static double YawFor(double dx, double dz)
        {
            // 未旋轉時牆的外法線 = (WallDirX, 0)。Unity yaw θ 把 (1,0) 轉到 (cos θ, -sin θ)
            double target = Math.Atan2(-dz, dx) * 180 / Math.PI;      // 把 +X 轉到 (dx,dz) 的角度
            double baseAng = WallDirX > 0 ? 0 : 180;
            return target - baseAng;
        }

        /// <summary>
        /// 一棟房子：寬 1 格（山牆面）、長 len 格（正面朝 front 方向，有門），floors 層。
        /// cx, cz 是房子中心，yaw 讓房子的正面（local -Z）朝向廣場。
        /// </summary>
        public static void House(List<TownPiece> list, double cx, double cz, double yaw, int len, int floors, int style, int seed)
        {
            var rnd = new Random(seed);
            double C = Cell;
            // 局部座標：長邊沿 X（cells i = 0..len-1），深 2 格（lz = ±C/2），正面 = -Z
            double hz = C / 2;
            for (int f = 0; f < floors; f++)
            {
                double y = f * C;
                bool stone = f == 0 && style != 2;
                string pre = stone ? "wall" : "wall-wood";
                for (int i = 0; i < len; i++)
                {
                    double lx = (i - (len - 1) / 2.0) * C;
                    // 正面（-Z）
                    string front;
                    if (f == 0 && i == len / 2) front = pre + (style == 1 ? "-doorway-round" : "-door");
                    else front = pre + (rnd.NextDouble() < 0.7 ? "-window-shutters" : (stone ? "-window-glass" : "-detail-cross"));
                    Add(list, front, cx, cz, yaw, lx, -hz, y, 0, -1);
                    // 背面（+Z）
                    Add(list, pre + (rnd.NextDouble() < 0.5 ? "-window-small" : ""), cx, cz, yaw, lx, hz, y, 0, 1);
                }
                // 兩側山牆（±X），每邊 2 格
                double ex = (len - 1) / 2.0 * C;
                for (int k = -1; k <= 1; k += 2)
                {
                    Add(list, pre + (f > 0 && k < 0 ? "-window-shutters" : ""), cx, cz, yaw, ex, k * hz, y, 1, 0);
                    Add(list, pre + (f > 0 && k > 0 ? "-window-small" : ""), cx, cz, yaw, -ex, k * hz, y, -1, 0);
                }
            }
            // 屋頂：前後兩排斜面，屋脊在中線（沿 X）；兩端用 roof-left / roof-right（含山牆三角）
            double ry = floors * C;
            for (int i = 0; i < len; i++)
            {
                double lx = (i - (len - 1) / 2.0) * C;
                for (int k = -1; k <= 1; k += 2)
                {
                    // 這一排的屋脊方向 = 往中線（local (0, -k)）
                    string p = "roof";
                    bool endA = i == 0, endB = i == len - 1;
                    if (endA || endB) p = (endA ^ (k > 0)) ? RoofEndA : RoofEndB;
                    if (len == 1) p = "roof";
                    Add(list, p, cx, cz, yaw, lx, k * hz, ry, 0, -k);
                }
            }
            // 煙囪
            {
                double lx = ((len - 1) / 2.0 - 0.3) * C * (rnd.NextDouble() < 0.5 ? 1 : -1);
                double wx, wz; Rot(yaw, lx, C * 0.3, out wx, out wz);
                list.Add(new TownPiece("chimney", cx + wx, ry, cz + wz, yaw, C * 0.75));
                list.Add(new TownPiece("chimney-top", cx + wx, ry + C * 0.75, cz + wz, yaw, C * 0.75));
            }
        }

        /// <summary>在房子局部座標 (lx, lz) 的格子放一面牆，外法線 = 局部 (nx, nz)</summary>
        static void Add(List<TownPiece> list, string piece, double cx, double cz, double yaw, double lx, double lz, double y, double nx, double nz)
        {
            // 純木板牆看起來像破洞，改用有灰泥的木骨架牆
            if (piece == "wall-wood") piece = ((int)(Math.Abs(lx * 7 + lz * 3 + y)) % 2 == 0) ? "wall-wood-detail-horizontal" : "wall-wood-detail-diagonal";
            double wx, wz; Rot(yaw, lx, lz, out wx, out wz);
            double dx, dz; Rot(yaw, nx, nz, out dx, out dz);
            list.Add(new TownPiece(piece, cx + wx, y, cz + wz, YawFor(dx, dz), Cell));
        }

        // ───────── 城牆圍起來的城鎮（2026-12 新風格，參考城堡市集插畫）─────────
        // 「c:」開頭的零件來自 Kenney Castle Kit（Assets/Resources/Castle），其他來自 Fantasy Town Kit。

        /// <summary>城牆位置（公尺）：東西 x = ±WallX、南 z = WallS、北 z = WallN；東西門在 z = GateZ</summary>
        public const double WallX = 36, WallS = -28, WallN = 36, GateZ = 4;

        /// <summary>四座城門：{ x, z, 出城方向 dx, dz }，順序是南、北、西、東</summary>
        public static readonly double[][] Gates =
        {
            new[] { 0.0, WallS, 0, -1 }, new[] { 0.0, WallN, 0, 1 }, new[] { -WallX, GateZ, -1, 0 }, new[] { WallX, GateZ, 1, 0 }
        };

        /// <summary>這個點在不在城牆內（margin &gt; 0 時範圍往外擴）</summary>
        /// <summary>這張地圖有沒有城鎮（由 MapRegistry.Select 設定）</summary>
        public static bool Enabled = true;

        public static bool InTown(double x, double z, double margin)
        {
            if (!Enabled) return false;
            return Math.Abs(x) < WallX + margin && z > WallS - margin && z < WallN + margin;
        }

        /// <summary>true = 城牆、角塔、城門改放 Meshy 模型（TownBuilder 設定）；零件名稱是「meshy:模型名稱」，scale 欄位放寬度（公尺）</summary>
        public static bool UseMeshyCastle = false;
        const double MeshyWallLen = 10.0;   // 一塊 Meshy 城牆大約多長（模型長是高的 3 倍：10 公尺長 ≈ 3.3 公尺高）

        /// <summary>一段連續的城牆（第 a～b 格）平均分成幾塊 Meshy 城牆，每塊多 0.3 公尺跟隔壁重疊</summary>
        static void MeshyWallRun(List<TownPiece> list, double x0, double z0, double dx, double dz, int n, int a, int b, double yaw)
        {
            double step = n == 0 ? 0 : 1.0 / n;   // 一格在線段上的比例
            double len = (b - a + 1) * Cell;
            int k = Math.Max(1, (int)Math.Round(len / MeshyWallLen));
            double ta = (a - 0.5) * step, seg = (b - a + 1) * step / k;
            for (int j = 0; j < k; j++)
            {
                double t = ta + seg * (j + 0.5);
                list.Add(new TownPiece("meshy:castle_wall", x0 + dx * t, 0, z0 + dz * t, yaw, len / k + 0.3));
            }
        }

        static void Solid(List<TownFootprint> fps, double x, double z, double hx, double hz)
        {
            fps.Add(new TownFootprint { x = x, z = z, yaw = 0, hx = hx, hz = hz, radius = Math.Sqrt(hx * hx + hz * hz) + 0.5 });
        }

        /// <summary>方塔：塔座、mids 層塔身、藍色尖頂、旗子</summary>
        static void SquareTower(List<TownPiece> list, List<TownFootprint> fps, double x, double z, int mids)
        {
            if (UseMeshyCastle)
            {
                list.Add(new TownPiece("meshy:castle_tower", x, 0, z, 0, Cell + 0.4));
                Solid(fps, x, z, Cell / 2, Cell / 2);
                return;
            }
            double y = 0;
            list.Add(new TownPiece("c:tower-square-base", x, y, z, 0, Cell)); y += 1.01 * Cell;
            for (int i = 0; i < mids; i++)
            {
                list.Add(new TownPiece(i % 2 == 0 ? "c:tower-square-mid-windows" : "c:tower-square-mid", x, y, z, 90 * i, Cell));
                y += 1.01 * Cell;
            }
            list.Add(new TownPiece("c:tower-square-top-roof-high", x, y, z, 0, Cell));
            list.Add(new TownPiece("c:flag-pennant", x, y + 1.3 * Cell, z, 90, Cell));
            Solid(fps, x, z, Cell / 2, Cell / 2);
        }

        /// <summary>直線城牆，每 4 公尺一塊；skip 裡的格子留給城門</summary>
        static void WallLine(List<TownPiece> list, List<TownFootprint> fps, double x0, double z0, double x1, double z1, int[] skip)
        {
            double dx = x1 - x0, dz = z1 - z0;
            int n = (int)Math.Round(Math.Sqrt(dx * dx + dz * dz) / Cell);
            double yaw = Math.Atan2(dx, dz) * 180 / Math.PI + 90;
            if (UseMeshyCastle)
            {
                // 擋路區塊照舊每格一塊；模型改成每段連續的城牆分幾塊放
                int a = -1;
                for (int i = 0; i <= n + 1; i++)
                {
                    bool wall = i <= n && Array.IndexOf(skip, i) < 0;
                    if (wall)
                    {
                        if (a < 0) a = i;
                        double t = n == 0 ? 0 : (double)i / n;
                        Solid(fps, x0 + dx * t, z0 + dz * t, Cell / 2, Cell / 2);
                    }
                    else if (a >= 0) { MeshyWallRun(list, x0, z0, dx, dz, n, a, i - 1, yaw); a = -1; }
                }
                return;
            }
            for (int i = 0; i <= n; i++)
            {
                if (Array.IndexOf(skip, i) >= 0) continue;
                double t = n == 0 ? 0 : (double)i / n, x = x0 + dx * t, z = z0 + dz * t;
                list.Add(new TownPiece("c:wall", x, 0, z, yaw, Cell));
                Solid(fps, x, z, Cell / 2, Cell / 2);
            }
        }

        /// <summary>城門：兩側方塔＋中間拱門（上面有城垛）＋長旗；yaw 0 = 南北的門、90 = 東西的門</summary>
        static void Gate(List<TownPiece> list, List<TownFootprint> fps, double x, double z, double yaw)
        {
            double r = Rad(yaw), ax = Math.Cos(r), az = -Math.Sin(r);   // 沿著城牆的方向
            if (UseMeshyCastle)
            {
                // 一個 Meshy 城門（兩座塔＋拱門）蓋住三格；正面（紅布條）朝城外。兩座塔的擋路區塊照舊
                double ox = yaw == 90 ? Math.Sign(x) : 0, oz = yaw == 90 ? 0 : Math.Sign(z);
                list.Add(new TownPiece("meshy:castle_gate", x, 0, z, Math.Atan2(ox, oz) * 180 / Math.PI, 3 * Cell + 0.4));
                Solid(fps, x - ax * Cell, z - az * Cell, Cell / 2, Cell / 2);
                Solid(fps, x + ax * Cell, z + az * Cell, Cell / 2, Cell / 2);
            }
            else
            {
                SquareTower(list, fps, x - ax * Cell, z - az * Cell, 1);
                SquareTower(list, fps, x + ax * Cell, z + az * Cell, 1);
                list.Add(new TownPiece("c:tower-square-arch", x, 0, z, yaw, Cell));
                list.Add(new TownPiece("c:tower-square-top", x, 1.01 * Cell, z, yaw, Cell));
                list.Add(new TownPiece("c:flag-banner-long", x - az * 0.5, 0.2 * Cell, z + ax * 0.5, yaw + 90, Cell));
            }
            Solid(fps, x - ax * 1.6, z - az * 1.6, 0.35, 0.35);   // 拱門兩邊的柱子
            Solid(fps, x + ax * 1.6, z + az * 1.6, 0.35, 0.35);
        }

        /// <summary>攤位：kind 決定紅布、綠布或沒有布棚；偶數的旁邊放一張凳子</summary>
        static void Stall(List<TownPiece> list, double x, double z, double yaw, int kind)
        {
            string n = kind % 3 == 0 ? "stall-red" : kind % 3 == 1 ? "stall-green" : "stall";
            list.Add(new TownPiece(n, x, 0, z, yaw, Cell * 0.75));
            if (kind % 2 == 0) list.Add(new TownPiece("stall-stool", x + 1.2 * Math.Cos(Rad(yaw)), 0, z - 1.2 * Math.Sin(Rad(yaw)), 0, Cell * 0.75));
        }

        /// <summary>一棟房子＋佔地（yaw = 背面朝向，正面朝廣場）</summary>
        /// <summary>true = 房子不拼零件，只記下位置（TownBuilder 改放 Meshy 房子）；每筆 { cx, cz, yaw, len, floors, seed }</summary>
        public static bool UseHouseSlots = false;
        public static readonly List<double[]> HouseSlots = new List<double[]>();

        static void HouseAt(List<TownPiece> list, List<TownFootprint> fps, double cx, double cz, double yaw, int len, int floors, int style, int seed)
        {
            if (UseHouseSlots) HouseSlots.Add(new[] { cx, cz, yaw, len, floors, (double)seed });
            else House(list, cx, cz, yaw, len, floors, style, seed);
            fps.Add(new TownFootprint { x = cx, z = cz, yaw = yaw, hx = len * Cell / 2 + 0.4, hz = Cell + 0.4, radius = len * Cell / 2 + 2.8 });
        }

        /// <summary>整個城鎮：四面城牆與城門、方形石板市集與攤位、紅屋頂房屋、噴水池</summary>
        public static List<TownPiece> Build(List<TownFootprint> footprints)
        {
            var list = new List<TownPiece>();
            var fps = footprints;
            HouseSlots.Clear();

            // 城牆、城門、四角塔
            WallLine(list, fps, -WallX, WallS, WallX, WallS, new[] { 8, 9, 10 }); Gate(list, fps, 0, WallS, 0);
            WallLine(list, fps, -WallX, WallN, WallX, WallN, new[] { 8, 9, 10 }); Gate(list, fps, 0, WallN, 0);
            WallLine(list, fps, -WallX, WallS, -WallX, WallN, new[] { 7, 8, 9 }); Gate(list, fps, -WallX, GateZ, 90);
            WallLine(list, fps, WallX, WallS, WallX, WallN, new[] { 7, 8, 9 }); Gate(list, fps, WallX, GateZ, 90);
            SquareTower(list, fps, -WallX, WallS, 2); SquareTower(list, fps, WallX, WallS, 2);
            SquareTower(list, fps, -WallX, WallN, 2); SquareTower(list, fps, WallX, WallN, 2);

            // 房屋：北排、南排、東西兩側（四條出城路都留空）
            HouseAt(list, fps, -26, 26, 0, 3, 2, 0, 11); HouseAt(list, fps, -12, 26, 0, 2, 2, 1, 12);
            HouseAt(list, fps, 12, 26, 0, 2, 2, 0, 13); HouseAt(list, fps, 26, 26, 0, 3, 2, 1, 14);
            HouseAt(list, fps, -26, -18, 180, 3, 2, 1, 15); HouseAt(list, fps, -13, -18, 180, 2, 1, 0, 16);
            HouseAt(list, fps, 13, -18, 180, 2, 2, 1, 17); HouseAt(list, fps, 26, -18, 180, 3, 1, 0, 18);
            HouseAt(list, fps, -28, -6, -90, 2, 2, 0, 19); HouseAt(list, fps, -28, 14, -90, 2, 2, 1, 20);
            HouseAt(list, fps, 28, -6, 90, 2, 2, 1, 21); HouseAt(list, fps, 28, 14, 90, 2, 1, 0, 22);

            // 噴水池（兩層，位置不變）
            list.Add(new TownPiece("fountain-round-detail", 0, 0, 3, 0, 4.2));
            list.Add(new TownPiece("pillar-stone", 0, 0, 3, 0, 2.2));
            list.Add(new TownPiece("fountain-round", 0, 2.0, 3, 45, 1.5));
            list.Add(new TownPiece("pillar-stone", 0, 2.0, 3, 45, 1.3));

            // 市集攤位：東西兩排面向廣場、北側一排；兩位商人的攤位維持原位與大小
            int k = 0;
            foreach (double z in new[] { -6.0, -1.5, 10.0, 14.5 }) { Stall(list, -12, z, 90, k++); Stall(list, 12, z, -90, k++); }
            foreach (double x in new[] { -8.0, -4.0, 4.0, 8.0 }) Stall(list, x, 17, 180, k++);
            list.Add(new TownPiece("stall-green", -5, 0, 6.6, 0, 2.6));
            list.Add(new TownPiece("stall-red", 5, 0, 6.6, 0, 2.6));

            // 路燈、推車、長椅（都避開四條出城路）
            double[][] lamps = { new[] { -16.0, -10 }, new[] { 16.0, -10 }, new[] { -16.0, 19 }, new[] { 16.0, 19 }, new[] { -3.0, -12.5 }, new[] { 3.0, -12.5 } };   // (±3, -12.5)：避開廣場花壇 (±3.64, -8.78)
            foreach (var l in lamps) list.Add(new TownPiece("lantern", l[0], 0, l[1], 0, 2.6));
            list.Add(new TownPiece("cart-high", -6, 0, -16.5, 90, Cell));   // 原本 (-19, -11)：讓出運河，移到南門西側
            list.Add(new TownPiece("cart", 6, 0, -16.5, 80, Cell));         // 原本 (19, -8)：移到南門東側
            // 長椅拿掉：放在運河旁會擋住看橋的視線
            return list;
        }
    }
}
