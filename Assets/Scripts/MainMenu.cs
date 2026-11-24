using UnityEngine;

public class MainMenu : MonoBehaviour
{
    public void OnStartButtonPressed() => GameManager.Instance.StartGame();
}
