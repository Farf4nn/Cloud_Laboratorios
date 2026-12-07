using System.IO;
using UnityEditor;

namespace Cloud2026.EditorTools
{
    /// <summary>Creates the Lab 8 scene once when the project first imports this builder.</summary>
    [InitializeOnLoad]
    internal static class CombateLab8SceneBootstrap
    {
        static CombateLab8SceneBootstrap()
        {
            EditorApplication.delayCall += CreateIfMissing;
        }

        private static void CreateIfMissing()
        {
            if (File.Exists("Assets/Scenes/CombateLab8.unity")) return;
            CombateLab8SceneBuilder.CreateScene();
        }
    }
}
