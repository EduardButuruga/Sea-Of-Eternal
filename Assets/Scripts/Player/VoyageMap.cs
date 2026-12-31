using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One mesh for the compass and all contacts, including large bounty waves.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class VoyageMap : MaskableGraphic
{
    private readonly List<Vector2> contacts = new();
    private Vector2? boss, chest;
    private static readonly Color32 Ink = new(8, 24, 37, 255);
    private static readonly Color32 Brass = new(233, 182, 98, 255);
    private static readonly Color32 Grid = new(55, 102, 113, 255);

    public int Refresh(WaveManager waves, Vector2 center)
    {
        contacts.Clear();
        boss = chest = null;
        int remaining = waves.PendingEnemies;
        var objects = waves.WaveObjects;
        for (int i = 0; i < objects.Count; i++)
        {
            var enemy = objects[i];
            if (!enemy || !enemy.activeSelf || enemy.CompareTag("Treasure")) continue;
            if (enemy.TryGetComponent<IFlatDamageTarget>(out var target) && !target.Alive) continue;
            remaining++;
            var point = Project((Vector2)enemy.transform.position - center);
            if (enemy == waves.ActiveBoss) boss = point;
            else contacts.Add(point);
        }
        if (waves.WaterChest) chest = Project((Vector2)waves.WaterChest.transform.position - center);
        SetVerticesDirty();
        return remaining;
    }

    // North is up. Keep distant contacts just inside the compass.
    public static Vector2 Project(Vector2 offset) => Vector2.ClampMagnitude(offset * 4.5f, 119f);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Disc(mesh, Vector2.zero, 138, Ink);
        Disc(mesh, Vector2.zero, 135, Brass);
        Disc(mesh, Vector2.zero, 131, Ink);
        Disc(mesh, Vector2.zero, 126, new Color32(18, 54, 68, 255));
        Disc(mesh, Vector2.zero, 87, Grid);
        Disc(mesh, Vector2.zero, 85, new Color32(21, 61, 74, 255));
        Disc(mesh, Vector2.zero, 45, Grid);
        Disc(mesh, Vector2.zero, 43, new Color32(24, 67, 79, 255));
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI / 16;
            var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            var edge = new Vector2(dir.y, -dir.x);
            if (i % 4 == 0) Quad(mesh, dir * 62, dir * 62, edge, Grid);
            Quad(mesh, dir * 128, dir * (i % 4 == 0 ? 8 : 4), edge * (i % 4 == 0 ? 3 : 1.5f), Brass);
        }
        Disc(mesh, new Vector2(0, 132), 9, Ink, 4);
        Disc(mesh, new Vector2(0, 132), 6, Brass, 4);
        foreach (var point in contacts)
        {
            Disc(mesh, point, 7, Ink, 8);
            Disc(mesh, point, 5, new Color32(255, 99, 77, 255), 8);
        }
        if (chest.HasValue)
        {
            Quad(mesh, chest.Value, Vector2.right * 9, Vector2.up * 7, Ink);
            Quad(mesh, chest.Value, Vector2.right * 7, Vector2.up * 5, Brass);
            Quad(mesh, chest.Value, Vector2.right * 2, Vector2.up * 4, Ink);
        }
        if (boss.HasValue)
        {
            Disc(mesh, boss.Value, 15, Ink, 4);
            Disc(mesh, boss.Value, 12, Brass, 4);
            Disc(mesh, boss.Value, 8, new Color32(235, 44, 60, 255), 4);
        }
        Disc(mesh, Vector2.zero, 12, Ink, 12);
        Disc(mesh, Vector2.zero, 9, new Color32(96, 248, 239, 255), 12);
        Disc(mesh, Vector2.zero, 5, Color.white, 12);
    }

    private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color32 tint, int sides = 64)
    {
        int start = mesh.currentVertCount;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2 / sides;
            mesh.AddVert(center + radius * new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)), tint, Vector2.zero);
            if (i >= 2) mesh.AddTriangle(start, start + i - 1, start + i);
        }
    }

    private static void Quad(VertexHelper mesh, Vector2 center, Vector2 a, Vector2 b, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center - a - b, tint, Vector2.zero);
        mesh.AddVert(center - a + b, tint, Vector2.zero);
        mesh.AddVert(center + a + b, tint, Vector2.zero);
        mesh.AddVert(center + a - b, tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
