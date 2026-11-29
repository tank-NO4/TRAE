using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MicroGarden.EditorTools
{
    /// <summary>
    /// 菜单入口：Tools/微菜园/生成示例场景。
    /// 生成一个包含场景生成器与任务玩法的空场景并保存，进入 Play 后自动搭建房间与陈设，
    /// 并把日历格接到任务系统上。
    /// </summary>
    public static class MicroGardenSceneGenerator
    {
        private const string SceneFolder = "Assets/MicroGarden/Scenes";
        private const string ScenePath = SceneFolder + "/MicroGarden.unity";

        [MenuItem("Tools/微菜园/生成示例场景")]
        public static void CreateExampleScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("MicroGardenScene");
            root.AddComponent<MicroGarden.Scene.MicroGardenSceneBuilder>();
            root.AddComponent<GameSample.MicroGarden.Unity.MicroGardenBootstrap>();

            EnsureFolder(SceneFolder);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("已生成场景：" + ScenePath + "。进入 Play 模式即可看到房间、盆栽、日历、时钟与园艺工具，日历格会随任务完成状态变色。");
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
