using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectOverload.Core.Interfaces;

namespace ProjectOverload.Core.Services
{
    public enum SoundType
    {
        BgmMain,
        ButtonClick,
        PlayerMove,
        CellPush,
        Explosion,
        LevelComplete
    }

    [Serializable]
    public struct SoundMapping
    {
        public SoundType Type;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume;
    }

    public class AudioManager : MonoBehaviour, IService
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource _bgmSource;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Audio Clips")]
        [SerializeField] private List<SoundMapping> _soundMappings;

        private Dictionary<SoundType, SoundMapping> _soundDictionary;

        public void Initialize()
        {
            _soundDictionary = new Dictionary<SoundType, SoundMapping>();
            foreach (var mapping in _soundMappings)
            {
                if (!_soundDictionary.ContainsKey(mapping.Type))
                {
                    _soundDictionary.Add(mapping.Type, mapping);
                }
            }
        }

        public void PlayBGM(SoundType type)
        {
            if (_soundDictionary.TryGetValue(type, out var mapping))
            {
                _bgmSource.clip = mapping.Clip;
                _bgmSource.volume = mapping.Volume;
                _bgmSource.loop = true;
                _bgmSource.Play();
            }
            else
            {
                Debug.LogWarning($"[AudioManager] BGM missing for: {type}");
            }
        }

        public void PlaySFX(SoundType type)
        {
            if (_soundDictionary.TryGetValue(type, out var mapping))
            {
                // PlayOneShot allows multiple SFX to overlap without cutting each other off
                _sfxSource.PlayOneShot(mapping.Clip, mapping.Volume);
            }
            else
            {
                Debug.LogWarning($"[AudioManager] SFX missing for: {type}");
            }
        }
    }
}