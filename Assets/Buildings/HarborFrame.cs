using System.Collections.Generic;
using UnityEngine;

// The orthographic camera looks along +Z. Offset the back corners in XY
// so the roof pitch and the shaded return wall remain visible from above.
internal static class HarborFrame
{
    public static Mesh Create(bool office)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 tint)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            Color color = tint;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            for (int i = 0; i < 4; i++) colors.Add(color);
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        float width = office ? .97f : .84f;
        float floor = office ? -1.05f : -.86f;
        Vector3 left = new(-width, floor, 0);
        Vector3 right = new(width, floor, 0);
        Vector3 back = new(.31f, .22f, .7f);
        Vector3 shadow = new(.47f, -.16f, .01f);
        Face(left, right + back, right + back + shadow, left + shadow, new(19, 13, 30, 134));

        Color32 beam = new(53, 31, 35, 255);
        Vector3 eave = new(width, -.12f, 0);
        Face(right, right + back, eave + back, eave, beam);
        for (int i = 0; i < 5; i++)
        {
            Vector3 a = Vector3.Lerp(right, eave, i / 5f);
            Vector3 b = Vector3.Lerp(right, eave, (i + .83f) / 5f);
            Face(a, a + back, b + back, b, new(103, 61, 43, 255));
        }

        Vector3 ridge = new(width - .18f, office ? .58f : .51f, 0);
        eave.x += .09f;
        Face(eave, eave + back, ridge + back, ridge, new(26, 29, 47, 255));
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = Vector3.Lerp(eave, ridge, i / 6f);
            Vector3 b = Vector3.Lerp(eave, ridge, (i + .8f) / 6f);
            Face(a, a + back, b + back, b, new(56, 68, 87, 255));
        }
        Vector3 cap = Vector3.up * .05f;
        Face(eave, eave + back, eave + back + cap, eave + cap, new(177, 105, 50, 255));

        // Two projecting treads with separate dark risers.
        for (int i = 0; i < 2; i++)
        {
            Vector3 a = new(-.34f, floor - .08f - .09f * i, -.1f * i);
            Vector3 b = a + Vector3.right * .68f;
            Vector3 lip = new(0, -.05f, -.1f);
            Face(a, b, b + lip, a + lip, new(195, 126, 72, 255));
            Face(a + lip, b + lip, b + lip - cap, a + lip - cap, beam);
        }

        var mesh = new Mesh { name = office ? "Harbor office" : "Workshop" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }
}
