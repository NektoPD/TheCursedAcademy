#if CURSED_CRAZYGAMES
using System.Runtime.InteropServices;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YG
{
    [DefaultExecutionOrder(10000)]
    internal sealed class CrazyBridge : MonoBehaviour
    {
        internal const string Language = "en";

        [DllImport("__Internal", EntryPoint = "AcademyDevice")]
        internal static extern string Device();
        [DllImport("__Internal")] private static extern string AcademyLoad();
        [DllImport("__Internal")] private static extern void AcademySave(string json);
        [DllImport("__Internal")] private static extern void AcademyGameplay(int playing);
        [DllImport("__Internal")] private static extern int AcademyMuted();

        private static bool _invalidSave;
        private static bool _background;
        private static bool _transition;
        private static bool _playing;
        private bool _playableScene;
        internal static bool ControlsEnabled { private get; set; }

        internal static void Load()
        {
            string json = AcademyLoad();
            if (json == null)
            {
                YG2.SetDefaultSaves();
                return;
            }

            try
            {
                YG2.saves = JsonConvert.DeserializeObject<SavesYG>(json)
                    ?? throw new JsonSerializationException("Empty progress");
            }
            catch (JsonException error)
            {
                // BootLoader saves immediately. Never overwrite unreadable progress.
                _invalidSave = true;
                Debug.LogWarning(error.Message);
                YG2.SetDefaultSaves();
            }
        }

        internal static void Save(SavesYG saves)
        {
            if (!_invalidSave)
                AcademySave(JsonConvert.SerializeObject(saves));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            var host = new GameObject(nameof(CrazyBridge));
            DontDestroyOnLoad(host);
            host.AddComponent<CrazyBridge>();
            UpdateVolume();
        }

        private void OnEnable() => SceneManager.activeSceneChanged += SceneChanged;
        private void OnDisable() => SceneManager.activeSceneChanged -= SceneChanged;

        private void SceneChanged(Scene previous, Scene current)
        {
            SetPlaying(false);
            _transition = false;
            _playableScene = current.name == "Tutorial" || current.name == "TestGameScene";
        }

        internal static void BeginTransition()
        {
            _transition = true;
            SetPlaying(false);
        }

        internal static void SetBackground(bool value)
        {
            _background = value;
            UpdateVolume();
        }

        private static void UpdateVolume()
        {
            float volume = _background || AcademyMuted() != 0 ? 0f : 1f;
            if (AudioListener.volume != volume)
                AudioListener.volume = volume;
        }

        private void LateUpdate()
        {
            UpdateVolume();
            // CrazyGames handles changes of browser focus itself.
            if (!_background && Application.isFocused)
                SetPlaying(_playableScene && !_transition && ControlsEnabled &&
                    Time.timeScale > 0f && !UI.Animation.WindowAnimation.HasActiveWindows);
        }

        private static void SetPlaying(bool playing)
        {
            if (_playing == playing) return;
            _playing = playing;
            AcademyGameplay(playing ? 1 : 0);
        }
    }
}
#endif
