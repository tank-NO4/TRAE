namespace GameFramework.Save
{
    /// <summary>
    /// 存档序列化器。Unity 下用 JsonUtility 实现，测试工程可用 System.Text.Json。
    /// </summary>
    public interface ISaveSerializer
    {
        string Serialize<T>(T data);

        T Deserialize<T>(string text);
    }
}
