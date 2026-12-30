using UnityEngine;

internal static class VoyageTextures
{
    private static Texture2D Bake(string name, int w, int h, System.Func<float, float, Color> sample)
    {
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, true)
        {
            name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
        };
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            pixels[y * w + x] = sample(x + .5f, y + .5f);
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    internal static Texture2D Liquid()
    {
        var texture = Bake("Ruby current", 102, 10, (x, y) =>
        {
            // Tile the glints across the moving fill without stretching them at low health.
            int glint = ((int)x + (int)y) % 34;
            if (y < 1) return new Color32(109, 22, 53, 255);
            if (y < 3) return new Color32(173, 31, 57, 255);
            if (y > 9) return new Color32(255, 148, 88, 255);
            if (y > 7 && glint < 8) return new Color32(255, 204, 129, 255);
            if (y > 6 || glint < 3) return new Color32(251, 82, 61, 255);
            return new Color32(225, 47, 60, 255);
        });
        texture.wrapModeU = TextureWrapMode.Repeat;
        return texture;
    }
}
