using UnityEngine;
using UnityEngine.SceneManagement;
using Deserted.Core;

namespace Deserted.UI
{
    public class MainMenuManager : MonoBehaviour
    {
        public void SelectPhone()
        {
            GameMode.IsMobile = true;
            LoadGame();
        }

        public void SelectPC()
        {
            GameMode.IsMobile = false;
            LoadGame();
        }

        private static void LoadGame()
        {
            // Try by name first (requires scene in Build Settings), fall back to path
            int idx = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/TestScene.unity");
            if (idx >= 0)
                SceneManager.LoadScene(idx);
            else
                SceneManager.LoadScene("Assets/Scenes/TestScene.unity");
        }
    }
}
