using UnityEditor;
using UnityEditor.SceneManagement;

namespace TheLightHouse.Editor
{
    public static class PhaseEightEntry
    {
        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Performance QA", System.StringComparison.Ordinal) ||
                string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_PROBE")))
                throw new System.InvalidOperationException("Use a disposable performance project and an output directory.");

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
            EditorApplication.EnterPlaymode();
        }
    }
}
