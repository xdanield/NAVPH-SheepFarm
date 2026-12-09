using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    [SerializeField] private GameObject zombiePrefab;
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private SheepBreeder sheepBreeder;
    [SerializeField] private LaneLayout laneLayout;

    [Header("How many")]
    [SerializeField] private int firstNightZombies = 10;
    [SerializeField] private int extraZombiesPerNight = 2;
    [SerializeField] private int sheepPerExtraZombie = 10;

    [Header("Timing")]
    [SerializeField] private int waveCount = 3;
    [SerializeField] private float firstWaveDelay = 3f;
    [SerializeField] private float pauseBetweenWaves = 10f;
    [SerializeField] private float minTimeBetweenZombies = 0.5f;
    [SerializeField] private float maxTimeBetweenZombies = 1.5f;
    [SerializeField] private float maxWaveTime = 90f;

    private int total;
    private List<GameObject> spawnedZombies = new List<GameObject>();

    public int WaveCount => waveCount;
    public int CurrentWave { get; private set; }
    public float Progress { get; private set; }

    void OnEnable()
    {
        dayNightCycle.PhaseChanged += OnPhaseChanged;
    }

    void OnDisable()
    {
        dayNightCycle.PhaseChanged -= OnPhaseChanged;
    }

    void Update()
    {
        if (total <= 0) return;

        int defeated = 0;
        foreach (GameObject zombie in spawnedZombies)
        {
            if (zombie == null)
            {
                defeated++;
            }
        }
        Progress = (float)defeated / total;
    }

    public float GetWaveMarker(int wave)
    {
        if (total <= 0)
        {
            return (wave + 1f) / waveCount;
        }

        int zombiesUntilWaveEnd = (wave + 1) * (total / waveCount);
        if (wave == waveCount - 1)
        {
            zombiesUntilWaveEnd = total;
        }
        return (float)zombiesUntilWaveEnd / total;
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase == DayPhase.Night)
        {
            StartCoroutine(RunNight());
        }
    }

    private int GetZombieCount()
    {
        int night = dayNightCycle.DayNumber;
        int count = firstNightZombies + extraZombiesPerNight * (night - 1);

        int extraSheep = sheepBreeder.sheep.Count - 10;
        if (extraSheep > 0)
        {
            count += extraSheep / sheepPerExtraZombie;
        }

        return count;
    }

    private IEnumerator RunNight()
    {
        total = GetZombieCount();
        spawnedZombies.Clear();
        Progress = 0f;
        CurrentWave = 1;
        Debug.Log("Night " + dayNightCycle.DayNumber + ": " + total + " zombies in " + waveCount + " waves");

        yield return new WaitForSeconds(firstWaveDelay);

        for (int wave = 0; wave < waveCount; wave++)
        {
            CurrentWave = wave + 1;

            int zombiesInWave = total / waveCount;
            if (wave == waveCount - 1)
            {
                zombiesInWave += total % waveCount;
            }

            for (int i = 0; i < zombiesInWave; i++)
            {
                SpawnZombie();
                yield return new WaitForSeconds(Random.Range(minTimeBetweenZombies, maxTimeBetweenZombies));
            }

            float waveTime = 0f;
            while (ZombiesLeft() > 0 && waveTime < maxWaveTime)
            {
                yield return new WaitForSeconds(0.5f);
                waveTime += 0.5f;
            }

            Debug.Log("Wave " + (wave + 1) + " cleared");

            if (wave < waveCount - 1)
            {
                yield return new WaitForSeconds(pauseBetweenWaves);
            }
        }

        RemoveLeftoverZombies();
        dayNightCycle.EndNight();
    }

    private void SpawnZombie()
    {
        int lane = Random.Range(0, laneLayout.Lanes);
        GameObject zombie = Instantiate(zombiePrefab, laneLayout.GetSpawnPosition(lane), Quaternion.identity);
        spawnedZombies.Add(zombie);
    }

    private int ZombiesLeft()
    {
        return FindObjectsByType<ZombieAI>(FindObjectsSortMode.None).Length;
    }

    private void RemoveLeftoverZombies()
    {
        foreach (ZombieAI zombie in FindObjectsByType<ZombieAI>(FindObjectsSortMode.None))
        {
            Destroy(zombie.gameObject);
        }
    }
}