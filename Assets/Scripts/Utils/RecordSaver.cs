using UnityEngine;
using YG;

namespace Utils
{
    public class RecordSaver : MonoBehaviour
    {
        [SerializeField] private string _leaderboard = "mainLeaderboard";

        private string PrefKey => $"LB_RECORD_SECONDS_{_leaderboard}";

        private void OnEnable()
        {
            YG2.onGetSDKData += TryUploadSavedRecord;
            TryUploadSavedRecord();
        }

        private void OnDisable()
        {
            SaveRecordNow();
            YG2.onGetSDKData -= TryUploadSavedRecord;
        }

        public float GetCurrentRunSeconds()
        {
            return Time.timeSinceLevelLoad;
        }

        public float GetSavedRecordSeconds()
        {
#if CURSED_CRAZYGAMES
            return YG2.saves.BestRunSeconds;
#else
            return PlayerPrefs.GetFloat(PrefKey, 0f);
#endif
        }

        public void SaveRecordNow()
        {
            float current = GetCurrentRunSeconds();
            float saved = GetSavedRecordSeconds();

            if (current > saved)
            {
#if CURSED_CRAZYGAMES
                YG2.saves.BestRunSeconds = current;
                YG2.SaveProgress();
#else
                PlayerPrefs.SetFloat(PrefKey, current);
                PlayerPrefs.Save();
#endif
            }

            TryUploadSavedRecord();
        }

        private void TryUploadSavedRecord()
        {
#if !CURSED_CRAZYGAMES
            if (!YG2.isSDKEnabled || !YG2.player.auth)
                return;

            float saved = GetSavedRecordSeconds();

            if (saved > 0f)
                YG2.SetLBTimeConvert(_leaderboard, saved);
#endif
        }
    }
}
