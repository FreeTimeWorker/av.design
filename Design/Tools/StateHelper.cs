using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Design.Tools
{
    public static class StateHelper
    {
        private static readonly ConcurrentDictionary<string, object> _memoryStore = new();
        private static readonly string _filePath = "state_cache.json";

        // 保存任意类型到内存
        public static void SaveToMemory(string key, object value)
        {
            _memoryStore[key] = value;
        }

        // 从内存读取任意类型
        public static T? LoadFromMemory<T>(string key)
        {
            return _memoryStore.TryGetValue(key, out var value) ? (T?)value : default;
        }

        // 保存所有内存状态到统一文件
        public static void SaveAllToFile()
        {
            var dict = new Dictionary<string, object>(_memoryStore);
            var json = JsonSerializer.Serialize(dict);
            File.WriteAllText(_filePath, json);
        }

        // 从统一文件加载所有状态到内存
        public static void LoadAllFromFile()
        {
            if (!File.Exists(_filePath)) return;
            var json = File.ReadAllText(_filePath);
            var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(json);
            if (dict != null)
            {
                foreach (var kvp in dict)
                    _memoryStore[kvp.Key] = kvp.Value;
            }
        }
        // 保存单个 ViewModel 状态到内存和文件
        public static void SaveState(string key, object viewModel)
        {
            _memoryStore[key] = viewModel;
            SaveAllToFile();
        }

        // 加载单个 ViewModel 状态
        public static T? LoadState<T>(string key)
        {
            LoadAllFromFile();
            if (_memoryStore.TryGetValue(key, out var value))
            {
                // 反序列化为目标类型
                if (value is JsonElement elem)
                {
                    return elem.Deserialize<T>();
                }
                return (T?)value;
            }
            return default;
        }
    }
}
