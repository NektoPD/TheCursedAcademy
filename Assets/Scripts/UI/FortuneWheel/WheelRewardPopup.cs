using System;
using System.Collections;
using System.Collections.Generic;
using AudioLogic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Utils;

namespace UI.FortuneWheel
{
    public class WheelRewardPopup : UI.Window
    {
        [SerializeField] private Image _icon;
        [FormerlySerializedAs("_closeButton")]
        [SerializeField] private Button _claimButton;
        [SerializeField] private Sprite _goldIcon;
        [SerializeField] private AudioClip _showClip;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private WheelRewardView _rewardCardPrefab;
        [SerializeField] private RectTransform _rewardsContent;
        [SerializeField] private RectTransform _rewardsContentWithoutBuffs;
        [SerializeField] private ScrollRect _rewardsScroll;
        [SerializeField] private ScrollRect _rewardsScrollWithoutBuffs;
        [SerializeField] private WheelRewardStatsView _statsView;

        [Header("Reward Appearance")]
        [SerializeField, Min(0.01f)] private float _rewardAppearDuration = 0.3f;
        [SerializeField, Min(0f)] private float _rewardAppearDelay = 0.08f;
        [SerializeField] private AudioClip _rewardAppearClip;

        [Header("Reward Scrolling")]
        [SerializeField, Min(0.01f)] private float _autoScrollDuration = 0.45f;

        private readonly List<WheelRewardView> _spawnedRewards = new();
        private RectTransform _activeRewardsContent;
        private ScrollRect _activeRewardsScroll;
        private bool _confirmationPending;
        private Coroutine _presentationRoutine;
        private Tween _scrollTween;
        private bool _isPopupOpen;

        public event Action Confirmed;

        private void OnEnable()
        {
            Opened += OnPopupOpened;
            if (_claimButton != null)
                _claimButton.onClick.AddListener(OnClaimPressed);
        }

        private void OnDisable()
        {
            Opened -= OnPopupOpened;
            StopPresentation();
            if (_claimButton != null)
                _claimButton.onClick.RemoveListener(OnClaimPressed);
        }

        private void OnPopupOpened()
        {
            _isPopupOpen = true;
        }

        public override void CloseWindow()
        {
            StopPresentation();
            base.CloseWindow();
        }

        public override void CloseUnscaledTime()
        {
            StopPresentation();
            base.CloseUnscaledTime();
        }

        public void ShowRewards(IReadOnlyList<WheelReward> rewards,
            IReadOnlyDictionary<PerkType, float> baseStats = null)
        {
            if (rewards == null || rewards.Count == 0)
                return;

            var displayRewards = new List<WheelReward>(rewards.Count);
            bool hasBuffs = false;
            bool hasGold = false;
            foreach (var reward in rewards)
            {
                if (IsDisplayable(reward))
                {
                    displayRewards.Add(reward);
                    hasBuffs |= reward.Type == WheelRewardType.Buff;
                    hasGold |= reward.Type == WheelRewardType.Gold;
                }
            }

            if (displayRewards.Count == 0)
                return;

            bool useRewardScroll = hasBuffs || hasGold;
            RectTransform content = useRewardScroll ? _rewardsContent : _rewardsContentWithoutBuffs;
            if (_claimButton == null || content == null || _rewardCardPrefab == null)
                return;

            BeginShow(true, baseStats, hasBuffs, useRewardScroll);
            _presentationRoutine = StartCoroutine(RevealRewards(displayRewards));
        }

        private static bool IsDisplayable(WheelReward reward)
        {
            if (reward == null)
                return false;

            return reward.Type switch
            {
                WheelRewardType.Item => reward.Item != null,
                WheelRewardType.Gold => true,
                WheelRewardType.Buff => reward.Buff != null,
                _ => false
            };
        }

        private static string GetBuffDescription(WheelBuffData buff)
        {
            return Translator.Translate(
                "x" + buff.Multiplier.ToString("0.##") + " на " + buff.DurationSeconds.ToString("0.##") + " сек",
                "x" + buff.Multiplier.ToString("0.##") + " for " + buff.DurationSeconds.ToString("0.##") + " sec",
                "x" + buff.Multiplier.ToString("0.##") + " " + buff.DurationSeconds.ToString("0.##") + " sn");
        }

        private void BeginShow(bool batch, IReadOnlyDictionary<PerkType, float> baseStats,
            bool hasBuffs, bool useRewardScroll)
        {
            StopPresentation();
            bool showRewardScroll = batch && useRewardScroll;
            bool showItemOnlyScroll = batch && !useRewardScroll;
            if (batch)
            {
                _activeRewardsContent = showRewardScroll ? _rewardsContent : _rewardsContentWithoutBuffs;
                _activeRewardsScroll = showRewardScroll ? _rewardsScroll : _rewardsScrollWithoutBuffs;
            }

            if (_statsView != null)
                _statsView.BeginPreview(batch && hasBuffs ? baseStats : null);

            _isPopupOpen = false;
            foreach (var card in _spawnedRewards)
            {
                if (card == null)
                    continue;

                card.gameObject.SetActive(false);
                Destroy(card.gameObject);
            }
            _spawnedRewards.Clear();

            if (_rewardsScroll != null)
            {
                _rewardsScroll.StopMovement();
                _rewardsScroll.gameObject.SetActive(showRewardScroll);
            }
            if (_rewardsScrollWithoutBuffs != null)
            {
                _rewardsScrollWithoutBuffs.StopMovement();
                _rewardsScrollWithoutBuffs.gameObject.SetActive(showItemOnlyScroll);
            }
            if (_rewardsContent != null)
                _rewardsContent.gameObject.SetActive(showRewardScroll);
            if (_rewardsContentWithoutBuffs != null)
                _rewardsContentWithoutBuffs.gameObject.SetActive(showItemOnlyScroll);

            if (_icon != null)
                _icon.gameObject.SetActive(!batch);

            SetIcon(null);
            _confirmationPending = true;
#if CURSED_CRAZYGAMES
            _claimButton.gameObject.SetActive(false);
#else
            _claimButton.interactable = !batch;
#endif
            OpenUnscaledTime();
            PlayShowSound();
        }

        private void SetIcon(Sprite sprite)
        {
            if (_icon == null)
                return;

            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
        }

        private void PlayShowSound()
        {
            if (_showClip != null)
                GetAudioSource().PlayOneShot(_showClip);
        }

        private AudioSource GetAudioSource()
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();

            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }

            _audioSource.ignoreListenerPause = true;
            AudioSingleton.RouteSfx(_audioSource);
            return _audioSource;
        }

        private void OnClaimPressed()
        {
            if (!_confirmationPending || _presentationRoutine != null)
                return;

            _confirmationPending = false;
            _claimButton.interactable = false;
            Confirmed?.Invoke();
        }

        private IEnumerator RevealRewards(IReadOnlyList<WheelReward> rewards)
        {
            while (!_isPopupOpen)
                yield return null;

            for (int i = 0; i < rewards.Count; i++)
            {
                WheelReward reward = rewards[i];
                var card = Instantiate(_rewardCardPrefab, _activeRewardsContent, false);
                _spawnedRewards.Add(card);
                card.gameObject.SetActive(true);

                string title = reward.Type == WheelRewardType.Gold
                    ? Translator.Translate("Золото", "Gold", "Altın")
                    : reward.Label;
                string description = reward.Type switch
                {
                    WheelRewardType.Gold => "+" + reward.GoldAmount,
                    WheelRewardType.Buff => GetBuffDescription(reward.Buff),
                    _ => reward.Item.Description
                };
                Sprite sprite = reward.Type == WheelRewardType.Gold ? _goldIcon : reward.Sprite;
                card.Initialize(title, description, sprite, reward.ItemStats);
                card.PrepareAppearance();
                if (reward.Type == WheelRewardType.Buff && _statsView != null)
                    _statsView.AddBuff(reward.Buff);
                RebuildRewardLayout();

                if (i == 0 && _activeRewardsScroll != null)
                {
                    _activeRewardsScroll.StopMovement();
                    _activeRewardsScroll.horizontalNormalizedPosition = 0f;
                    _activeRewardsScroll.verticalNormalizedPosition = 1f;
                }

                AudioClip clip = _rewardAppearClip != null ? _rewardAppearClip : _showClip;
                if (clip != null)
                    GetAudioSource().PlayOneShot(clip);

                yield return card.PlayAppearance(_rewardAppearDuration).WaitForCompletion();

                if (i < rewards.Count - 1 && _rewardAppearDelay > 0f)
                    yield return new WaitForSecondsRealtime(_rewardAppearDelay);
            }

            RebuildRewardLayout();
            if (rewards.Count > 3 && HasScrollOverflow())
            {
                _activeRewardsScroll.StopMovement();
                Vector2 start = _activeRewardsScroll.normalizedPosition;
                Vector2 end = new Vector2(
                    _activeRewardsScroll.horizontal ? 1f : start.x,
                    _activeRewardsScroll.vertical ? 0f : start.y);
                _scrollTween = DOTween.To(
                        () => _activeRewardsScroll.normalizedPosition,
                        position => _activeRewardsScroll.normalizedPosition = position,
                        end,
                        Mathf.Max(0.01f, _autoScrollDuration))
                    .SetEase(Ease.InOutSine)
                    .SetUpdate(true);
                yield return _scrollTween.WaitForCompletion();
                _scrollTween = null;
            }

#if CURSED_CRAZYGAMES
            yield return new WaitForSecondsRealtime(1.2f);
            _presentationRoutine = null;
            OnClaimPressed();
#else
            _presentationRoutine = null;
            _claimButton.interactable = true;
#endif
        }

        private void RebuildRewardLayout()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_activeRewardsContent);
        }

        private bool HasScrollOverflow()
        {
            if (_activeRewardsScroll == null || _activeRewardsContent == null)
                return false;

            RectTransform viewport = _activeRewardsScroll.viewport != null
                ? _activeRewardsScroll.viewport
                : (RectTransform)_activeRewardsScroll.transform;
            return (_activeRewardsScroll.horizontal && _activeRewardsContent.rect.width > viewport.rect.width + 1f)
                || (_activeRewardsScroll.vertical && _activeRewardsContent.rect.height > viewport.rect.height + 1f);
        }

        private void StopPresentation()
        {
            if (_presentationRoutine != null)
                StopCoroutine(_presentationRoutine);
            _presentationRoutine = null;
            _scrollTween?.Kill();
            _scrollTween = null;
            _activeRewardsContent = null;
            _activeRewardsScroll = null;
            _isPopupOpen = false;
            _confirmationPending = false;
            if (_claimButton != null)
                _claimButton.interactable = false;

            foreach (var card in _spawnedRewards)
            {
                if (card != null)
                    card.StopAppearance();
            }

            if (_statsView != null)
                _statsView.StopAppearance();
        }
    }
}
