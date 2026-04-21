using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    // === Основные сцены ===

    public void LoadMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void LoadGame()
    {
        SceneManager.LoadScene("Game");
    }

    public void LoadSecretGame()
    {
        SceneManager.LoadScene("GameSecret");
    }

    // === Универсальные методы ===

    // Если вдруг где-то всё-таки понадобится загрузка по имени
    public void LoadSceneByName(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // Перезагрузка текущей сцены (оставляем, вдруг пригодится)
    public void ReloadCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
