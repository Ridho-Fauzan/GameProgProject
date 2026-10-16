using UnityEngine;

/// <summary>
/// Kanvas pixel sederhana untuk menggambar sprite pixel art secara prosedural (dari kode).
/// Koordinat (0,0) = kiri bawah.
/// </summary>
public class PixelCanvas
{
    public readonly int Width;
    public readonly int Height;
    readonly Color32[] pixels;

    public PixelCanvas(int width, int height)
    {
        Width = width;
        Height = height;
        pixels = new Color32[width * height];
    }

    public static Color32 Rgb(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    public static int Hash(int x, int y, int seed = 0)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 362437;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7fffffff;
        }
    }

    bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public void Set(int x, int y, Color32 c)
    {
        if (InBounds(x, y)) pixels[y * Width + x] = c;
    }

    public Color32 Get(int x, int y) => InBounds(x, y) ? pixels[y * Width + x] : default;

    public bool IsEmpty(int x, int y) => Get(x, y).a == 0;

    public void Rect(int x, int y, int w, int h, Color32 c)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                Set(i, j, c);
    }

    public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
    {
        if (rx <= 0f || ry <= 0f) return;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float dx = (x + 0.5f - cx) / rx;
                float dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Set(x, y, c);
            }
        }
    }

    public void Polygon(Vector2[] points, Color32 c)
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (PointInPolygon(new Vector2(x + 0.5f, y + 0.5f), points)) Set(x, y, c);
    }

    static bool PointInPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    /// <summary>Tambahkan outline 1px di sekitar semua pixel yang tidak transparan.</summary>
    public void Outline(Color32 c)
    {
        var source = (Color32[])pixels.Clone();
        bool Filled(int x, int y) => InBounds(x, y) && source[y * Width + x].a > 0;

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (Filled(x, y)) continue;
                if (Filled(x - 1, y) || Filled(x + 1, y) || Filled(x, y - 1) || Filled(x, y + 1))
                    pixels[y * Width + x] = c;
            }
        }
    }

    public Texture2D ToTexture()
    {
        var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
