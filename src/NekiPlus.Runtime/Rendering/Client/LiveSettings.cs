using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NekiPlus.Runtime.Logo;

namespace NekiPlus.Runtime.Rendering.Client
{
    // neki keeps every setting in one list; writing to a setting object
    // makes neki save it in the player's config.
    public sealed class LiveSettings
    {
        public const string SpeedKey = "NekiPlusRenderSpeed";
        public const string PauseKey = "NekiPlusRenderPause";
        public const string NameKey = "NekiPlusRenderName";
        public const string FolderKey = "NekiPlusRenderFolder";
        public const string TabKey = "NekiPlusRenderTab";
        public const string VolumeKey = "NekiPlusRenderVolume";
        public const string ResultsKey = "NekiPlusRenderResults";
        public const string LogoInsideKey = "NekiPlusLogoInside";
        public const string LogoLettersKey = "NekiPlusLogoLetters";
        public const string ScoreKey = "NekiPlusShowScoreOnPpBoards";
        public const string PreviewsKey = "NekiPlusNoticePreviews";
        public const string SoundKey = "NekiPlusNoticeSound";
        public const string Background = "Background";
        public const string Fast = "Fast";

        private const string On = "1";

        private readonly IDictionary<string, object> settings;

        public LiveSettings(IDictionary<string, object> settings)
        {
            this.settings = settings;
        }

        public bool IsBackground
        {
            get => Text(SpeedKey) != Fast;
            set => Set(SpeedKey, value ? Background : Fast);
        }

        public bool PausesInPlay
        {
            get => Flag(PauseKey);
            set => Set(PauseKey, value);
        }

        public string Tab
        {
            get => Text(TabKey);
            set => Set(TabKey, value);
        }

        // As loud as the game until the player picks something else.
        public int PreviewVolume
        {
            get => Number(VolumeKey, Number(WorkerSettings.MasterKey, 100));
            set => Set(VolumeKey,
                value.ToString(CultureInfo.InvariantCulture));
        }

        public bool HasResultsButton => Flag(ResultsKey);

        public bool ShowsNotices => Flag(PreviewsKey);

        public bool HasNoticeSound => Flag(SoundKey);

        public string NamePattern => Text(NameKey);

        public string Folder
        {
            get => Text(FolderKey);
            set => Set(FolderKey, value);
        }

        public LogoColours Logo
        {
            get => LogoColours.Read(
                Text(LogoInsideKey), Text(LogoLettersKey));
            set
            {
                Set(LogoInsideKey, ColourText.Of(value.Inside));
                Set(LogoLettersKey, ColourText.Of(value.Letters));
            }
        }

        public void Flip(string key)
        {
            Set(key, !Flag(key));
        }

        public bool IsUsual(string key)
        {
            return UsualOf(key) is bool isOn
                ? isOn == Flag(key)
                : UsualText(key) == Text(key);
        }

        public void Reset(string key)
        {
            if (UsualOf(key) is bool isOn)
            {
                Set(key, isOn);
                return;
            }
            Set(key, UsualText(key));
        }

        public object Setting(string key)
        {
            return settings[key];
        }

        public string Text(string key)
        {
            return settings.TryGetValue(key, out object? setting)
                ? setting?.ToString() ?? string.Empty : string.Empty;
        }

        public bool Flag(string key)
        {
            return Text(key) == On;
        }

        public int Number(string key, int other)
        {
            return int.TryParse(Text(key), out int number) ? number : other;
        }

        public Dictionary<string, string> Snapshot()
        {
            return settings
                .Where(pair => pair.Value != null)
                .ToDictionary(pair => pair.Key, pair => Text(pair.Key));
        }

        public void Set<T>(string key, T value)
        {
            object setting = settings[key];
            setting.GetType().GetMethods()
                .Single(method => !method.IsStatic
                    && method.ReturnType == typeof(void)
                    && method.GetParameters().Length == 1
                    && method.GetParameters()[0].ParameterType == typeof(T)
                    && (typeof(T) == typeof(bool)
                        || method.Name == "SetValue"))
                .Invoke(setting, new object?[] { value });
        }

        private string UsualText(string key)
        {
            return UsualOf(key)?.ToString() ?? string.Empty;
        }

        // The usual value is the only field neki leaves open.
        private object? UsualOf(string key)
        {
            object setting = settings[key];
            return setting.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Single().GetValue(setting);
        }
    }
}
