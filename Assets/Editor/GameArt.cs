using UnityEngine;
using static PixelCanvas;

/// <summary>
/// Semua pixel art game digambar di sini (tanpa aset eksternal).
/// Kalau mau ganti dengan sprite sendiri, cukup timpa file PNG di Assets/Art/Generated.
/// </summary>
public static class GameArt
{
    // Palet warna
    static readonly Color32 OutlineDark = Rgb(34, 32, 52);
    static readonly Color32 Skin = Rgb(255, 204, 170);
    static readonly Color32 Hair = Rgb(110, 66, 38);
    static readonly Color32 Shirt = Rgb(220, 64, 64);
    static readonly Color32 ShirtDark = Rgb(170, 40, 50);
    static readonly Color32 Pants = Rgb(52, 74, 150);
    static readonly Color32 Shoe = Rgb(70, 44, 30);
    static readonly Color32 Eye = Rgb(25, 25, 35);
    static readonly Color32 White = Rgb(255, 255, 255);

    // ------------------------------------------------------------ PLAYER

    /// <summary>
    /// Gambar 1 frame player 16x16 (menghadap kanan).
    /// bob = naik/turun badan, lx/rx = posisi kaki, lFoot/rFoot = tinggi telapak, arm* = offset tangan.
    /// </summary>
    public static PixelCanvas Player(int bob, int lx, int lFoot, int rx, int rFoot, int armFront, int armBack)
    {
        var c = new PixelCanvas(16, 16);
        int hip = 4 + bob;

        // tangan belakang
        c.Rect(4, 5 + bob + armBack, 1, 3, ShirtDark);
        c.Set(4, 5 + bob + armBack, Skin);

        // kaki
        Leg(c, lx, lFoot, hip);
        Leg(c, rx, rFoot, hip);

        // badan + sabuk
        c.Rect(5, hip, 6, 5, Shirt);
        c.Rect(5, hip, 6, 1, Pants);

        // tangan depan
        c.Rect(11, 5 + bob + armFront, 1, 3, Shirt);
        c.Set(11, 5 + bob + armFront, Skin);

        // kepala, rambut, mata
        int hy = 9 + bob;
        c.Rect(4, hy, 8, 5, Skin);
        c.Rect(4, hy + 3, 8, 2, Hair);
        c.Rect(4, hy + 1, 2, 2, Hair);
        c.Rect(8, hy + 1, 1, 2, Eye);
        c.Rect(10, hy + 1, 1, 2, Eye);

        c.Outline(OutlineDark);
        return c;
    }

    static void Leg(PixelCanvas c, int x, int foot, int hip)
    {
        c.Rect(x, foot, 2, Mathf.Max(1, hip - foot), Pants);
        c.Rect(x, foot, 2, 1, Shoe);
    }

    public static PixelCanvas[] PlayerIdle() => new[]
    {
        Player(0, 5, 0, 9, 0, 0, 0),
        Player(-1, 5, 0, 9, 0, 0, 0),
    };

    public static PixelCanvas[] PlayerRun() => new[]
    {
        Player(0, 3, 1, 10, 0, 1, -1),
        Player(1, 6, 0, 8, 1, 0, 0),
        Player(0, 4, 0, 10, 1, -1, 1),
        Player(1, 8, 0, 6, 1, 0, 0),
    };

    public static PixelCanvas PlayerJump() => Player(1, 4, 2, 9, 1, 2, 1);
    public static PixelCanvas PlayerFall() => Player(0, 4, 0, 10, 1, 2, 2);

    // ------------------------------------------------------------ ENEMY

    public static PixelCanvas Slime(float rx, float ry)
    {
        var c = new PixelCanvas(16, 16);
        c.Ellipse(8f, ry, rx, ry, Rgb(60, 150, 70));
        c.Ellipse(8f, ry + 0.6f, rx - 0.8f, ry - 0.9f, Rgb(100, 205, 95));
        c.Ellipse(5f, ry * 1.35f, 1.4f, 1f, Rgb(185, 245, 170));

        int ey = Mathf.RoundToInt(ry);
        c.Rect(9, ey, 2, 2, White);
        c.Rect(12, ey, 2, 2, White);
        c.Set(10, ey, Eye);
        c.Set(13, ey, Eye);

        c.Outline(OutlineDark);
        return c;
    }

    public static PixelCanvas[] SlimeWalk() => new[]
    {
        Slime(6.5f, 4.5f),
        Slime(7f, 3.8f),
    };

    // ------------------------------------------------------------ CONSUMABLES

    public static PixelCanvas Coin(float rx)
    {
        var c = new PixelCanvas(16, 16);
        var dark = Rgb(205, 140, 25);
        var gold = Rgb(255, 210, 60);
        var shine = Rgb(255, 250, 205);

        c.Ellipse(8f, 8f, rx, 6.5f, dark);
        if (rx > 2f)
        {
            c.Ellipse(8f, 8f, rx - 1.3f, 5.2f, gold);
            c.Rect(8, 5, 1, 6, dark);
            int sx = Mathf.RoundToInt(8f - rx * 0.55f);
            c.Set(sx, 10, shine);
            c.Set(sx, 9, shine);
        }
        else
        {
            c.Rect(7, 3, 2, 10, gold);
        }
        c.Outline(OutlineDark);
        return c;
    }

    public static PixelCanvas[] CoinSpin() => new[] { Coin(6f), Coin(4f), Coin(1.5f), Coin(4f) };

    public static PixelCanvas Heart()
    {
        var c = new PixelCanvas(16, 16);
        var red = Rgb(230, 50, 70);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                float fx = (x + 0.5f - 8f) / 5.8f;
                float fy = (y + 0.5f - 7.4f) / 5.8f;
                float a = fx * fx + fy * fy - 1f;
                if (a * a * a - fx * fx * fy * fy * fy <= 0f) c.Set(x, y, red);
            }
        }
        c.Ellipse(5f, 10f, 1.3f, 1.3f, Rgb(255, 170, 180));
        c.Outline(OutlineDark);
        return c;
    }

    public static PixelCanvas Bolt()
    {
        var c = new PixelCanvas(16, 16);
        c.Polygon(new[]
        {
            new Vector2(10f, 15.5f), new Vector2(3.5f, 7f), new Vector2(7.5f, 7f),
            new Vector2(5.5f, 0.5f), new Vector2(13f, 9.5f), new Vector2(9f, 9.5f), new Vector2(12.5f, 15.5f),
        }, Rgb(110, 215, 255));
        c.Set(9, 13, White);
        c.Set(8, 12, White);
        c.Outline(OutlineDark);
        return c;
    }

    // ------------------------------------------------------------ WORLD TILES

    static Color32 DirtPixel(int x, int y)
    {
        int h = Hash(x, y, 7) % 23;
        if (h == 0 || h == 1) return Rgb(120, 76, 46);
        if (h == 2) return Rgb(182, 126, 78);
        if (h == 3) return Rgb(140, 132, 120);
        return Rgb(152, 98, 58);
    }

    public static PixelCanvas GrassTile()
    {
        var c = new PixelCanvas(16, 16);
        for (int x = 0; x < 16; x++)
        {
            int grassBottom = 10 + Hash(x, 0, 3) % 3;
            for (int y = 0; y < 16; y++)
            {
                if (y > grassBottom) c.Set(x, y, y == 15 ? Rgb(150, 225, 95) : Rgb(96, 190, 72));
                else if (y == grassBottom) c.Set(x, y, Rgb(58, 140, 52));
                else c.Set(x, y, DirtPixel(x, y));
            }
        }
        return c;
    }

    public static PixelCanvas DirtTile()
    {
        var c = new PixelCanvas(16, 16);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                c.Set(x, y, DirtPixel(x, y + 16));
        return c;
    }

    public static PixelCanvas PlatformTile()
    {
        var c = new PixelCanvas(16, 8);
        c.Rect(0, 0, 16, 8, Rgb(176, 112, 64));
        c.Rect(0, 6, 16, 2, Rgb(208, 145, 88));
        c.Rect(0, 0, 16, 1, Rgb(100, 60, 34));
        c.Rect(0, 1, 16, 1, Rgb(140, 88, 50));
        c.Rect(15, 1, 1, 6, Rgb(110, 66, 38));
        c.Set(2, 4, Rgb(90, 90, 100));
        c.Set(12, 4, Rgb(90, 90, 100));
        return c;
    }

    // ------------------------------------------------------------ BACKGROUND & DECOR

    public static PixelCanvas Mountains()
    {
        const int w = 128, h = 64;
        var c = new PixelCanvas(w, h);
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)w * Mathf.PI * 2f;
            int top = Mathf.Clamp(Mathf.RoundToInt(36f + 14f * Mathf.Sin(t) + 7f * Mathf.Sin(3f * t + 1.3f) + 3f * Mathf.Sin(7f * t + 0.4f)), 4, h - 2);
            for (int y = 0; y < top; y++)
            {
                Color32 col = y < 12 ? Rgb(104, 132, 182) : Rgb(118, 146, 196);
                if (top > 46 && y >= top - 4) col = Rgb(240, 246, 255);
                c.Set(x, y, col);
            }
        }
        return c;
    }

    public static PixelCanvas Hills()
    {
        const int w = 64, h = 32;
        var c = new PixelCanvas(w, h);
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)w * Mathf.PI * 2f;
            int top = Mathf.RoundToInt(15f + 5f * Mathf.Sin(2f * t) + 3f * Mathf.Sin(3f * t + 0.7f));
            for (int y = 0; y < top; y++)
                c.Set(x, y, y >= top - 2 ? Rgb(140, 205, 120) : Rgb(104, 176, 106));
        }
        return c;
    }

    public static PixelCanvas Cloud()
    {
        var c = new PixelCanvas(32, 16);
        var white = Rgb(255, 255, 255);
        c.Ellipse(9f, 6f, 6f, 4.5f, white);
        c.Ellipse(16f, 8f, 7f, 6f, white);
        c.Ellipse(23f, 6f, 6f, 4.5f, white);
        for (int x = 0; x < 32; x++)
            for (int y = 0; y < 3; y++)
                if (!c.IsEmpty(x, y)) c.Set(x, y, Rgb(222, 234, 250));
        return c;
    }

    public static PixelCanvas Bush()
    {
        var c = new PixelCanvas(24, 12);
        var green = Rgb(72, 160, 72);
        c.Ellipse(6f, 4f, 5f, 4f, green);
        c.Ellipse(12f, 5.5f, 6f, 5.5f, green);
        c.Ellipse(18f, 4f, 5f, 4f, green);
        c.Ellipse(10f, 8f, 2f, 1.3f, Rgb(120, 200, 100));
        c.Outline(Rgb(36, 90, 44));
        return c;
    }

    public static PixelCanvas Tree()
    {
        var c = new PixelCanvas(32, 48);
        c.Rect(14, 0, 4, 20, Rgb(122, 80, 46));
        c.Rect(14, 0, 1, 20, Rgb(96, 62, 36));
        var leaf = Rgb(60, 150, 70);
        c.Ellipse(16f, 29f, 11f, 10f, leaf);
        c.Ellipse(9f, 24f, 7f, 6f, leaf);
        c.Ellipse(23f, 24f, 7f, 6f, leaf);
        c.Ellipse(16f, 37f, 8f, 7f, leaf);
        c.Ellipse(12f, 33f, 4f, 3f, Rgb(96, 186, 92));
        c.Outline(Rgb(30, 70, 40));
        return c;
    }

    public static PixelCanvas Flag()
    {
        var c = new PixelCanvas(16, 32);
        c.Rect(4, 0, 8, 2, Rgb(130, 130, 140));
        c.Rect(7, 2, 2, 27, Rgb(210, 210, 220));
        c.Rect(8, 2, 1, 27, Rgb(160, 160, 175));
        c.Ellipse(8f, 30f, 1.6f, 1.6f, Rgb(255, 210, 60));
        for (int x = 9; x < 16; x++)
        {
            int inset = (x - 9) / 2;
            for (int y = 20 + inset; y <= 28 - inset; y++) c.Set(x, y, Rgb(230, 60, 60));
        }
        c.Set(10, 25, White);
        c.Set(10, 24, White);
        c.Outline(OutlineDark);
        return c;
    }
}
