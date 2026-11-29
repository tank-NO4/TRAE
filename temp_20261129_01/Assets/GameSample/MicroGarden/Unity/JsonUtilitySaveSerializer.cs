using GameFramework.Save;
using UnityEngine;

namespace GameSample.MicroGarden.Unity
{
    /// <summary>
    /// 使用 Unity JsonUtility 的序列化器。存档类型需为 public 字段 + [System.Serializable]。
    /// </summary>
    public sealed class JsonUtilitySaveSerializer : ISaveSerializer
    {
        public string Serialize<T>(T data)
        {
            return JsonUtility.ToJson(data, true);
        }

        public T Deserialize<T>(string text)
        {
            return JsonUtility.FromJson<T>(text);
        }
    }
}
