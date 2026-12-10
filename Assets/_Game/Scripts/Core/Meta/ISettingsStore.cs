namespace DoggoToss.Core
{
    /// <summary>Key/value persistence for settings (PlayerPrefs in the game, a dictionary in tests).</summary>
    public interface ISettingsStore
    {
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        int GetInt(string key, int fallback);
        void SetInt(string key, int value);
        string GetString(string key, string fallback);
        void SetString(string key, string value);
    }
}
