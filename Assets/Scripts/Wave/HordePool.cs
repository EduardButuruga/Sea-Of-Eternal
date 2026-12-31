using System.Collections.Generic;
using UnityEngine;

// Scoped to one contract. Retired targets wait for lingering damage and hit lists to expire.
public sealed class HordePool
{
    private readonly Dictionary<GameObject, Queue<(GameObject item, float ready)>> idle = new();
    private bool closed;
    public BountyScroll Scroll { get; }
    public int Kills { get; private set; }
    public int EnemyReuses { get; private set; }
    public int ShotReuses { get; private set; }
    public int PopupReuses { get; private set; }

    internal HordePool(BountyScroll scroll) => Scroll = scroll;

    internal GameObject Rent(GameObject prefab, Vector3 position, Quaternion rotation, out bool reused)
    {
        if (!idle.TryGetValue(prefab, out var queue)) idle[prefab] = queue = new();
        while (queue.Count > 0 && queue.Peek().ready <= Time.time)
        {
            var item = queue.Dequeue().item;
            if (!item) continue;
            reused = true;
            if (item.TryGetComponent<maxHealth>(out _)) EnemyReuses++;
            else if (item.TryGetComponent<Bullet>(out _)) ShotReuses++;
            else PopupReuses++;
            item.transform.SetPositionAndRotation(position, rotation);
            item.transform.localScale = prefab.transform.localScale;
            item.SetActive(true);
            return item;
        }
        reused = false;
        return Object.Instantiate(prefab, position, rotation);
    }

    internal void Return(GameObject prefab, GameObject item, float delay = 0)
    {
        if (closed || !idle.TryGetValue(prefab, out var queue) || queue.Count >= 128)
        {
            Object.Destroy(item);
            return;
        }
        item.SetActive(false);
        queue.Enqueue((item, Time.time + delay));
    }

    internal void RecordKill()
    {
        if (!closed && Kills < Scroll.Count) Kills++;
    }

    internal void Close()
    {
        closed = true;
        foreach (var queue in idle.Values)
            while (queue.Count > 0) Object.Destroy(queue.Dequeue().item);
        idle.Clear();
    }
}
