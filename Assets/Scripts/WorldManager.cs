using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WorldManager : MonoBehaviour
{
    public static WorldManager Instance { get; private set; }

    [SerializeField] private int[] worldScenes;
    [SerializeField] private float worldDuration = 10f;

    private bool isLoading;
    private float timer;
    private int worldIndex;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        LoadWorld(0);
    }

    private void Update()
    {
        if (isLoading) return;

        timer -= Time.deltaTime;
        if (timer < 0)
        {
            LoadWorld((worldIndex + 1) % worldScenes.Length);
        }
    }

    private void LoadWorld(int index)
    {
        StartCoroutine(LoadWorldRoutine(index));
    }

    private IEnumerator LoadWorldRoutine(int index)
    {
        isLoading = true;

        var load = SceneManager.LoadSceneAsync(worldScenes[index]);
        while (!load.isDone) yield return null;

        worldIndex = index;
        timer = worldDuration;
        isLoading = false;
    }
}
