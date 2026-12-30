using UnityEngine;

internal static class VoyageTextures
{
    private static Texture2D Bake(string name, int w, int h, System.Func<float, float, Color> sample)
    {
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, true)
        {
            name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
        };
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            pixels[y * w + x] = sample(x + .5f, y + .5f);
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    internal static Texture2D Medallion()
    {
        return Bake("Gilt level seal", 192, 192, (x, y) =>
        {
            var p = new Vector2(x - 96, y - 96);
            float light = .48f + (p.y - p.x * .32f) / 192;
            float radius = p.magnitude;
            Color edge = Color.Lerp(new Color32(130, 75, 36, 255), new Color32(231, 173, 86, 255), light);
            Color face = Color.Lerp(new Color32(243, 197, 126, 255), new Color32(255, 232, 179, 255), light);
            Color result = Color.Lerp(edge, face, 84 - radius);
            if (radius > 73 && radius < 77) result = Color.Lerp(result, edge, .45f);
            result.a = Mathf.Clamp01(93 - radius);
            return result;
        });
    }

    internal static Texture2D Frame(int width, int height, bool enamel)
    {
        return Bake(enamel ? "Wave enamel" : "Health frame", width, height, (x, y) =>
        {
            const float radius = 15;
            float dx = Mathf.Abs(x - width * .5f) - width * .5f + radius;
            float dy = Mathf.Abs(y - height * .5f) - height * .5f + radius;
            float inset = radius - new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude
                - Mathf.Min(Mathf.Max(dx, dy), 0);
            float t = y / height;
            Color c = new Color32(75, 42, 30, 255);
            if (inset >= 3 && inset < 7.5f)
                c = Color.Lerp(new Color32(160, 98, 54, 255), new Color32(246, 202, 125, 255), t);
            if (inset >= 10 && enamel)
                c = Color.Lerp(new Color32(16, 75, 64, 255), new Color32(46, 163, 109, 255), t);
            c.a = Mathf.Clamp01(inset + .5f) * (enamel ? 1 : Mathf.Clamp01(11 - inset));
            return c;
        });
    }

    internal static Texture2D Liquid()
    {
        var random = new System.Random(71);
        var bubbles = new Vector3[22];
        for (int i = 0; i < bubbles.Length; i++)
            bubbles[i] = new Vector3((float)random.NextDouble() * 256, 8 + (float)random.NextDouble() * 42,
                1.6f + (float)random.NextDouble() * 4.2f);

        var texture = Bake("Ruby current", 256, 64, (x, y) =>
        {
            float u = x / 256, v = y / 64;
            float wave = Mathf.Sin(2 * Mathf.PI * (3 * u + .9f * v));
            float swirl = Mathf.Sin(2 * Mathf.PI * (5 * u - 1.4f * v) + 1.7f);
            Color c = Color.Lerp(new Color(.42f, .02f, .06f), new Color(.95f, .22f, .24f), Mathf.Pow(v, .75f));
            c *= .93f + .08f * wave + .05f * swirl;
            foreach (var b in bubbles)
            {
                float dx = Mathf.Abs(x - b.x);
                float d = new Vector2(Mathf.Min(dx, 256 - dx) * 2.55f, y - b.y).magnitude;
                float edge = Mathf.Clamp01(1 - Mathf.Abs(d - b.z) / .9f);
                c = Color.Lerp(c, new Color(1, .72f, .66f), .45f * edge + .12f * Mathf.Clamp01(1 - d / b.z));
            }
            c = Color.Lerp(c, new Color(1, .78f, .74f), .38f * Mathf.InverseLerp(.8f, .97f, v));
            c *= Mathf.Lerp(.72f, 1, v / .22f);
            c.a = 1;
            return c;
        });
        texture.wrapModeU = TextureWrapMode.Repeat;
        return texture;
    }
}
