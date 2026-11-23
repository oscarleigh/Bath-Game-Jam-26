using UnityEngine;

public class MainMenu : MonoBehaviour
{
    public void OnStartButtonPressed() => WorldManager.Instance.StartGame();
}
