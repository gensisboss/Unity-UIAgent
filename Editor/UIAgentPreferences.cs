using UnityEditor;

namespace Dongyou.UIAgent.Editor
{
    // 模型连接参数只保存在当前工程的 UserSettings，不随 Package 或任务资产共享。
    [FilePath("UserSettings/UIAgentPreferences.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class UIAgentPreferences : ScriptableSingleton<UIAgentPreferences>
    {
        public string baseUrl = "https://client.dongyou.me";
        public string model = "gpt-6-astra";
        public bool responses = true;
        public string lastTaskGuid;
        public void Persist() { Save(true); }
    }
}
