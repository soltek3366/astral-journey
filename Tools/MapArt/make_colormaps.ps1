# 產生新風格的調色盤貼圖，並把用到的零件複製到專案（原始素材不會被修改）
#   powershell -ExecutionPolicy Bypass -File make_colormaps.ps1
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Split-Path -Parent (Split-Path -Parent $here)
$kits = Join-Path (Split-Path -Parent $project) "素材"
$townKit = Join-Path $kits "kenney_fantasy-town-kit\Models"
$castleKit = Join-Path $kits "kenney_castle-kit\Models"
$res = Join-Path $project "Assets\Resources"
New-Item -ItemType Directory -Force (Join-Path $res "Castle") | Out-Null

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
public static class MapColormap
{
    static Color Tint(Color c, double r, double g, double b, double gain)
    {
        double lum = (0.3 * c.R + 0.59 * c.G + 0.11 * c.B) / 255.0, k = Math.Min(1.2, lum * gain);
        return Color.FromArgb(c.A, F(r, k), F(g, k), F(b, k));
    }
    static int F(double v, double k) { return Math.Max(0, Math.Min(255, (int)(255 * v * k))); }

    /// <summary>mode：0 = 城鎮一般零件、1 = 城鎮屋頂、2 = 城堡</summary>
    public static void Run(string src, string dst, int mode)
    {
        using (var bmp = new Bitmap(src))
        using (var o = new Bitmap(bmp.Width, bmp.Height))
        {
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    var c = bmp.GetPixel(x, y); var t = c;
                    if (mode == 2) { if (x >= 384) t = Tint(c, 0.86, 0.84, 0.80, 1.05); }          // 橘色石牆 → 灰白石
                    else if (x >= 96 && x < 128 && c.G > c.R + 15) { if (mode == 1) t = Tint(c, 0.80, 0.36, 0.25, 1.25); }   // 綠屋頂 → 紅陶
                    else if (x >= 96 && x < 128 && c.B > c.R) t = Tint(c, 0.92, 0.89, 0.82, 1.12);   // 灰藍石頭 → 暖灰石
                    else if (x >= 288 && x < 320) t = Tint(c, 0.97, 0.92, 0.82, 1.10);               // 灰泥 → 米白
                    else if (x >= 352 && x < 384) t = Tint(c, 0.55, 0.37, 0.27, 1.0);                // 木骨架 → 深褐
                    o.SetPixel(x, y, t);
                }
            o.Save(dst, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@

$townTex = Join-Path $townKit "FBX format\Textures\colormap.png"
$castleTex = Join-Path $castleKit "FBX format\Textures\colormap.png"
[MapColormap]::Run($townTex, (Join-Path $res "Town\colormap_warm.png"), 0)
[MapColormap]::Run($townTex, (Join-Path $res "Town\colormap_roof.png"), 1)
[MapColormap]::Run($castleTex, (Join-Path $res "Castle\colormap.png"), 2)

# 城堡零件（第一階段用到的 9 個）＋授權檔
$castleParts = "tower-square-base", "tower-square-mid", "tower-square-mid-windows", "tower-square-top-roof-high", "tower-square-arch",
               "tower-square-top", "wall", "flag-pennant", "flag-banner-long"
foreach ($n in $castleParts) { Copy-Item (Join-Path $castleKit "FBX format\$n.fbx") (Join-Path $res "Castle\$n.fbx") -Force }
Copy-Item (Join-Path (Split-Path -Parent $castleKit) "License.txt") (Join-Path $res "Castle\Kenney_CastleKit_License.txt") -Force
# 城鎮零件（新配置多用到的 3 個）
foreach ($n in "stall", "stall-stool", "cart-high") { Copy-Item (Join-Path $townKit "FBX format\$n.fbx") (Join-Path $res "Town\$n.fbx") -Force }
"完成：3 張配色、$($castleParts.Count) 個城堡零件、3 個城鎮零件"
