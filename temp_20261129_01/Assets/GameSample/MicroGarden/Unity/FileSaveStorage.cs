using System.IO;
using System.Text;
using GameFramework;
using GameFramework.Save;
using UnityEngine;

namespace GameSample.MicroGarden.Unity
{
    /// <summary>
    /// 基于 persistentDataPath 的文件存档。每个 key 对应一个 .json 文件。
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _directory;

        public FileSaveStorage(string directory = null)
        {
            _directory = string.IsNullOrEmpty(directory) ? Application.persistentDataPath : directory;
        }

        public bool Exists(string key)
        {
            return File.Exists(GetPath(key));
        }

        public string Read(string key)
        {
            return File.ReadAllText(GetPath(key), Encoding.UTF8);
        }

        public void Write(string key, string content)
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(GetPath(key), content, Encoding.UTF8);
        }

        public void Delete(string key)
        {
            if (Exists(key))
            {
                File.Delete(GetPath(key));
            }
        }

        private string GetPath(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new GameFrameworkException("Save key is invalid.");
            }

            return Path.Combine(_directory, key + ".json");
        }
    }
}
