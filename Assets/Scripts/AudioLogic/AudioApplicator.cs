using UnityEngine;
using UnityEngine.UI;

namespace AudioLogic
{
    [RequireComponent(typeof(AudioSaver), typeof(Audio))]
    public class AudioApplicator : MonoBehaviour
    {
        [SerializeField] private Slider _masterVolume;
        [SerializeField] private Slider _ambientVolume;
        [SerializeField] private Slider _sfxVolume;

        private Audio _audio;

        private void Awake()
        {
            _audio = GetComponent<Audio>();
        }

        private void Start()
        {
            AudioSetting settings = AudioSaver.Load();

            if (settings == null)
                return;

            AudioSetting linearSettings = new AudioSetting(
                Audio.GetLinearVolume(settings.MasterVolume),
                Audio.GetLinearVolume(settings.AmbientVolume),
                Audio.GetLinearVolume(settings.SfxVolume));

            _audio.ApplySavedSettings(settings);
            ApplySlidersSettings(linearSettings);
        }

        private void ApplySlidersSettings(AudioSetting setting)
        {
            _masterVolume.SetValueWithoutNotify(setting.MasterVolume);
            _ambientVolume.SetValueWithoutNotify(setting.AmbientVolume);
            _sfxVolume.SetValueWithoutNotify(setting.SfxVolume);
        }

    }
}