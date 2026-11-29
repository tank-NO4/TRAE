namespace GameFramework.Save
{
    /// <summary>
    /// 存档读写载体（文件、PlayerPrefs、内存均可实现）。
    /// </summary>
    public interface ISaveStorage
    {
        bool Exists(string key);

        string Read(string key);

        void Write(string key, string content);

        void Delete(string key);
    }
}
