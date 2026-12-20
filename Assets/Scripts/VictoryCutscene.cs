using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VictoryCutscene : MonoBehaviour
{
  [SerializeField] private GameObject zombiePrefab;
  [SerializeField, Min(1)] private int crowdSize = 6;
  [SerializeField, Min(0)] private int centerCrowd = 6;
  [SerializeField] private float walkTime = 7f;
  [SerializeField] private float zoom = 7f;
  [SerializeField] private AudioClip victoryTrack;
  [SerializeField, Range(0f, 1f)] private float victoryVolume = 0.4f;
  [SerializeField] private GameObject victoryScreen;

  private bool playing;
  private Camera cam;
  private Transform focus;
  private Vector3 focusGoal;
  private float zoomGoal;

  public void Play(List<Transform> flock, Action onDone)
  {
    if (playing) return;
    StartCoroutine(Run(flock, onDone));
  }

  void Update()
  {
    if (!playing || focus == null) return;

    float k = 1f - Mathf.Exp(-3f * Time.deltaTime);
    focus.position = Vector3.Lerp(focus.position, focusGoal, k);
    cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, zoomGoal, k);
  }

  private IEnumerator Run(List<Transform> flock, Action onDone)
  {
    playing = true;
    FreezePlayer();
    StartCoroutine(PlayVictoryMusic());

    cam = Camera.main;
    focus = new GameObject("Cutscene Camera Focus").transform;
    focus.position = cam.transform.position;
    focusGoal = focus.position;
    zoomGoal = cam.orthographicSize;
    cam.GetComponent<CameraFollow>().SetTarget(focus);

    GameObject[] fences = GameObject.FindGameObjectsWithTag("PenFence");
    Bounds pen = new Bounds(fences.Length > 0 ? fences[0].transform.position : cam.transform.position, Vector3.zero);
    foreach (GameObject f in fences) pen.Encapsulate(f.transform.position);
    float edgeX = Location.Current != null ? Location.Current.Min.x + 1f : pen.min.x - 15f;

    List<GameObject> zombies = SpawnZombies(pen, edgeX);
    focusGoal = new Vector3(pen.min.x - 1f, pen.center.y, 0f);
    zoomGoal = zoom;
    yield return new WaitForSeconds(1f);

    foreach (Transform sheep in flock)
    {
      if (sheep == null || !sheep.TryGetComponent(out SheepMovement movement)) continue;
      if (sheep.TryGetComponent(out ExplosiveSheep explosive)) explosive.enabled = false;

      foreach (Collider2D c in sheep.GetComponentsInChildren<Collider2D>()) c.enabled = false;
      StartCoroutine(Charge(movement, edgeX));
    }
    foreach (GameObject z in zombies) StartCoroutine(WalkToEdge(z, edgeX));
    focusGoal = new Vector3((pen.min.x + edgeX) / 2f, pen.center.y, 0f);
    yield return new WaitForSeconds(walkTime + 0.5f);

    if (victoryScreen != null)
      for (Transform t = victoryScreen.transform; t != null; t = t.parent)
        t.gameObject.SetActive(true);

    playing = false;
    onDone?.Invoke();
  }

  private List<GameObject> SpawnZombies(Bounds pen, float edgeX)
  {
    List<GameObject> zombies = new List<GameObject>();
    for (int i = 0; i < crowdSize; i++)
    {
      float x = Mathf.Max(edgeX + 1.5f, pen.min.x - UnityEngine.Random.Range(2f, 8f));
      float y = UnityEngine.Random.Range(pen.min.y, pen.max.y);
      zombies.Add(SpawnZombie(new Vector3(x, y, 0f)));
    }

    Vector2 center = new Vector2(pen.min.x - 1f, pen.center.y);
    for (int i = 0; i < centerCrowd; i++)
    {
      float x = Mathf.Max(edgeX + 1.5f, center.x + UnityEngine.Random.Range(-2.5f, 2.5f));
      float y = center.y + UnityEngine.Random.Range(-5f, 5f);
      zombies.Add(SpawnZombie(new Vector3(x, y, 0f)));
    }
    return zombies;
  }

  private GameObject SpawnZombie(Vector3 at)
  {
    GameObject z = Instantiate(zombiePrefab, at, Quaternion.identity);
    if (z.TryGetComponent(out ZombieAI ai)) ai.enabled = false;

    foreach (Collider2D c in z.GetComponentsInChildren<Collider2D>()) c.enabled = false;
    if (z.TryGetComponent(out Rigidbody2D rb)) rb.simulated = false;
    return z;
  }

  private IEnumerator Charge(SheepMovement movement, float edgeX)
  {
    yield return new WaitForSeconds(UnityEngine.Random.Range(0f, 0.7f));
    if (movement == null) yield break;
    movement.ChargeAt(new Vector2(edgeX, movement.transform.position.y));

    yield return new WaitForSeconds(UnityEngine.Random.Range(0f, 2.5f));
    if (movement != null) movement.Bleat();
  }

  private IEnumerator WalkToEdge(GameObject z, float edgeX)
  {
    if (z == null) yield break;
    if (z.TryGetComponent(out SpriteRenderer sprite)) sprite.flipX = true;
    if (z.TryGetComponent(out Animator animator)) animator.SetBool("IsMoving", true);

    Vector3 from = z.transform.position;
    Vector3 to = new Vector3(edgeX, from.y, from.z);
    for (float t = 0f; t < walkTime; t += Time.deltaTime)
    {
      if (z == null) yield break;
      z.transform.position = Vector3.Lerp(from, to, t / walkTime);
      yield return null;
    }
    if (z != null) Destroy(z);
  }

  private IEnumerator PlayVictoryMusic()
  {
    MusicPlayer music = FindFirstObjectByType<MusicPlayer>();
    if (music == null || victoryTrack == null) yield break;

    AudioSource source = music.GetComponent<AudioSource>();
    music.enabled = false;

    float start = source.volume;
    for (float t = 0f; t < 1f; t += Time.deltaTime)
    {
      source.volume = Mathf.Lerp(start, 0f, t);
      yield return null;
    }

    source.Stop();
    source.clip = victoryTrack;
    source.loop = false;
    source.volume = victoryVolume * GameSettings.MusicVolume;
    source.Play();
  }

  private void FreezePlayer()
  {
    GameObject player = GameObject.FindWithTag("Player");
    if (player == null) return;

    if (player.TryGetComponent(out PlayerMovement movement)) movement.enabled = false;
    if (player.TryGetComponent(out PlayerAttack attack)) attack.enabled = false;
    if (player.TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;
    if (player.TryGetComponent(out Animator animator)) animator.SetBool("IsMoving", false);
  }
}
