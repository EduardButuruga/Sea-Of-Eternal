using UnityEngine;

// Portrait used only in the armory and the ship’s store.
public static class MusketeerArt
{
    private static Sprite soldier;
    public static Sprite Soldier => soldier ? soldier : soldier = Draw("Musketeer", 18, new[]
    {
        "...KKK..........",
        "..KWWRK.........",
        "..KWRRK.........",
        "...KRDKKKKK.....",
        "....KKBBBBBK....",
        "...KBBBBBBBK....",
        "..KKGGGGGGGKKK..",
        ".KBBBBBBBBBBBBK.",
        "..KKDDSSSSSKKK..",
        "....KDSWKSFSK...",
        "....KDSSSSFK....",
        "....KDDDDFK.....",
        "...KWWKKWWK.....",
        "..KBBGWWGBBK....",
        "..KBLBGGGLBK....",
        "..KSSBGGBSSK....",
        "...KKGGGGKK.....",
        "...KDDKKDDK.....",
        "...KKKKKKKK....."
    });

    private static Sprite Draw(string name, int pixels, string[] rows)
    {
        var texture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false)
            { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var palette = new Color32[]
        {
            new(30,18,30,255), new(47,56,95,255), new(72,136,177,255), new(247,173,104,255),
            new(255,215,100,255), new(255,243,210,255), new(211,41,46,255), new(111,51,32,255), new(185,91,55,255)
        };
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < texture.width; x++)
        {
            int index = "KBLSGWRDF".IndexOf(rows[y][x]);
            texture.SetPixel(x, rows.Length - 1 - y, index < 0 ? Color.clear : palette[index]);
        }
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, pixels);
    }
}
