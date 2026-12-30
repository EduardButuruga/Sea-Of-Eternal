using UnityEngine;

internal static class VoyageTextures
{
    private static Texture2D soul;

    internal static Texture2D Soul()
    {
        if (soul) return soul;
        // A sea spirit with a curling flame and a dark rim for both HUD backgrounds.
        string[] rows =
        {
            "............##......",
            "..........##b#......",
            ".........#bt#.......",
            ".......##btt#.......",
            ".....##bttwt##......",
            "....#bttwwwwtt##....",
            "...#btwwwwwwwwtt#...",
            "...#twwwwwwwwwwt#...",
            "..#btwwwwwwwwwwtb#..",
            "..#btww##wwww##tb#..",
            "..#btww##wwww##tb#..",
            "..#bttw##wwww##tb#..",
            "..#bbttwwwwwwwwtb#..",
            "..#bbttttwwwwtttb#..",
            ".#bbtttttttttttb#...",
            ".#btttbbtttbbttb#...",
            "#btbb###btb##btb#...",
            "###....#bb#..#bb#...",
            "........##....###...",
            "...................."
        };
        soul = Bake("Soul", 20, 20, (x, y) => rows[19 - (int)y][(int)x] switch
        {
            '#' => new Color32(18, 19, 52, 255),
            'b' => new Color32(18, 126, 166, 255),
            't' => new Color32(43, 246, 213, 255),
            'w' => new Color32(209, 255, 246, 255),
            _ => Color.clear
        });
        return soul;
    }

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
        var random = new System.Random(71);
        var bubbles = new Vector3[22];
        for (int i = 0; i < bubbles.Length; i++)
            bubbles[i] = new Vector3((float)random.NextDouble() * 256, 8 + (float)random.NextDouble() * 42,
                1.6f + (float)random.NextDouble() * 4.2f);

        var texture = Bake("Ruby current", 256, 64, (x, y) =>
        {
            x = Mathf.Floor(x / 4) * 4;
            y = Mathf.Floor(y / 4) * 4;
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
