using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private string menuScene = "MainMenu";

    [SerializeField] private string[] worldScenes;
    [SerializeField] private float worldDuration = 10f;

    private bool isLoading;
    private bool isTimerRunning;
    private float timer;
    private int currentWorldIndex;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (!isTimerRunning || isLoading) return;

        timer -= Time.deltaTime;
        if (timer < 0)
        {
            isTimerRunning = false;
            int next = currentWorldIndex + 1;
            if (next < worldScenes.Length)
            {
                // Show the upgrade choice, then load the next world once one is picked
                if (UpgradeScreen.Instance != null) UpgradeScreen.Instance.Show(() => LoadWorld(next));
                else LoadWorld(next);
            }
            else ReturnToMenu();
        }
    }

    private void Start() => ReturnToMenu();

    public void StartGame()
    {
        RunStats.Reset();   // fresh run, no upgrades yet
        LoadWorld(0);
    }

    private void ReturnToMenu()
    {
        isTimerRunning = false;
        StartCoroutine(LoadSceneRoutine(menuScene, false));
    }

    private void LoadWorld(int worldIndex)
    {
        isTimerRunning = false;
        currentWorldIndex = worldIndex;
        StartCoroutine(LoadSceneRoutine(worldScenes[worldIndex], true));
    }

    private IEnumerator LoadSceneRoutine(string sceneName, bool startTimer)
    {
        isLoading = true;

        var load = SceneManager.LoadSceneAsync(sceneName);
        while (!load.isDone) yield return null;

        timer = worldDuration;
        isTimerRunning = startTimer;
        isLoading = false;
    }
}
