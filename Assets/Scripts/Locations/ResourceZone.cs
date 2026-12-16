using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Regrows the gatherables of a whole location each morning instead of per-object timers.
/// Nodes near the entrance come back slower than the far ones, so a stripped entrance pushes
/// the player deeper (GDD: distance means better loot but more risk), and rare resources get
/// a zone-wide cap per morning so their daily income stays fixed no matter how many piles exist.
/// Gatherables with no matching rule keep their own regrowDays.
/// </summary>
public class ResourceZone : MonoBehaviour
{
    [Serializable]
    public class Rule
    {
        public ItemData item;
        [Tooltip("Mornings a depleted node waits before it can regrow at all.")]
        [Min(1)] public int restDays = 1;
        [Tooltip("Chance per morning at the entrance.")]
        [Range(0f, 1f)] public float chanceNear = 0.3f;
        [Tooltip("Chance per morning at the far end of the zone.")]
        [Range(0f, 1f)] public float chanceFar = 0.6f;
        [Tooltip("Regrows for sure after this many mornings. 0 = only by chance.")]
        [Min(0)] public int guaranteedAfterDays;
        [Tooltip("Most nodes of this kind that regrow in one morning. 0 = no limit.")]
        [Min(0)] public int maxPerMorning;
    }

    private class Node
    {
        public Gatherable gatherable;
        public Rule rule;
        public float distance01;
        public int daysDepleted;
    }

    [SerializeField] private string entryPath = "Points/ArrivalFromFarm";
    [SerializeField] private List<Rule> rules = new List<Rule>();

    private readonly Dictionary<Gatherable, Node> nodes = new Dictionary<Gatherable, Node>();
    private DayNightCycle dayNight;

    void Start()
    {
        var entry = transform.Find(entryPath);
        Vector2 from = entry != null ? (Vector2)entry.position : (Vector2)transform.position;
        if (entry == null) Debug.LogWarning($"{name}: '{entryPath}' not found, distances are measured from the zone origin.", this);

        float maxDistance = 0f;
        foreach (var g in GetComponentsInChildren<Gatherable>(true))
        {
            var rule = rules.FirstOrDefault(r => r.item != null && r.item == g.Item);
            if (rule == null) continue;

            g.RegrowManaged = true;
            g.Depleted += OnDepleted;
            float d = Vector2.Distance(from, g.transform.position);
            maxDistance = Mathf.Max(maxDistance, d);
            nodes[g] = new Node { gatherable = g, rule = rule, distance01 = d };
        }
        foreach (var n in nodes.Values)
            n.distance01 = maxDistance > 0f ? n.distance01 / maxDistance : 0f;

        dayNight = FindFirstObjectByType<DayNightCycle>();
        if (dayNight != null) dayNight.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (dayNight != null) dayNight.PhaseChanged -= OnPhaseChanged;
        foreach (var g in nodes.Keys)
            if (g != null) g.Depleted -= OnDepleted;
    }

    private void OnDepleted(Gatherable g)
    {
        if (nodes.TryGetValue(g, out var n)) n.daysDepleted = 0;
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase != DayPhase.Day) return;
        foreach (var n in nodes.Values)
            if (n.gatherable.IsDepleted) n.daysDepleted++;
        foreach (var rule in rules)
            Regrow(rule);
    }

    private void Regrow(Rule rule)
    {
        // Longest-waiting first, otherwise a per-morning cap could starve the same pile forever.
        var candidates = nodes.Values
            .Where(n => n.rule == rule && n.gatherable.IsDepleted && n.daysDepleted >= rule.restDays)
            .OrderBy(_ => UnityEngine.Random.value)
            .OrderByDescending(n => n.daysDepleted)
            .ToList();

        int regrown = 0;
        foreach (var n in candidates)
        {
            if (rule.maxPerMorning > 0 && regrown >= rule.maxPerMorning) break;
            bool due = rule.guaranteedAfterDays > 0 && n.daysDepleted >= rule.guaranteedAfterDays;
            float chance = Mathf.Lerp(rule.chanceNear, rule.chanceFar, n.distance01);
            if (!due && UnityEngine.Random.value >= chance) continue;
            if (n.gatherable.TryRegrow()) regrown++;
        }
    }
}
