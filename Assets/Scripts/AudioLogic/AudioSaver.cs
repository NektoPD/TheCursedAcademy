using UnityEngine;

namespace AudioLogic
{
    public class AudioSaver : MonoBehaviour
    {
        private const string MasterKey = "Master_volume";
        private const string AmbientKey = "Ambient_volume";
        private const string SfxKey = "Sfx_volume";

        private const float MissingVolume = -1000f;

        public static AudioSetting Load()
        {
            float master = PlayerPrefs.GetFloat(MasterKey, MissingVolume);
            float ambient = PlayerPrefs.GetFloat(AmbientKey, MissingVolume);
            float sfx = PlayerPrefs.GetFloat(SfxKey, MissingVolume);

            if (master == MissingVolume || ambient == MissingVolume || sfx == MissingVolume)
                return null;

            return new (master, ambient, sfx);
        }

        public void Save(float master, float ambient, float sfx)
        {
            PlayerPrefs.SetFloat(MasterKey, master);
            PlayerPrefs.SetFloat(AmbientKey, ambient);
            PlayerPrefs.SetFloat(SfxKey, sfx);
            PlayerPrefs.Save();
        }
    }
}