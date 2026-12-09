using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class TVInteractable : Interactable
    {
        [Header("TV Settings")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private Renderer screenRenderer;
        [SerializeField] private List<TVChannel> channels = new List<TVChannel>();
        [SerializeField] private int currentChannelIndex = 0;
        
        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private float volume = 0.5f;
        
        private bool isTVOn = false;
        
        protected override void Awake()
        {
            base.Awake();
            interactionType = InteractionType.TV;
            promptText = "Watch TV";
            
            if (videoPlayer != null)
            {
                videoPlayer.playOnAwake = false;
                videoPlayer.isLooping = true;
            }
            
            // Setup default channels if empty
            if (channels.Count == 0)
            {
                SetupDefaultChannels();
            }
        }
        
        private void SetupDefaultChannels()
        {
            channels.Add(new TVChannel { name = "News 24", description = "Local news & weather", videoClip = null, isNews = true });
            channels.Add(new TVChannel { name = "Action Movies", description = "Classic action films", videoClip = null });
            channels.Add(new TVChannel { name = "Comedy Central", description = "Sitcoms & standup", videoClip = null });
            channels.Add(new TVChannel { name = "Sports Zone", description = "Live sports & highlights", videoClip = null });
            channels.Add(new TVChannel { name = "Music TV", description = "Music videos & concerts", videoClip = null });
            channels.Add(new TVChannel { name = "Documentary", description = "Nature & history docs", videoClip = null });
        }
        
        protected override void HandleTVInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            if (!isTVOn)
            {
                TurnOnTV();
            }
            
            GameManager.Instance.UIManager.ShowTVChannelMenu(channels, currentChannelIndex,
                (index) => ChangeChannel(index),
                () => TurnOffTV());
            
            player.EndInteraction();
        }
        
        private void TurnOnTV()
        {
            isTVOn = true;
            PlayCurrentChannel();
            
            if (screenRenderer != null)
            {
                screenRenderer.material.EnableKeyword("_EMISSION");
            }
        }
        
        private void TurnOffTV()
        {
            isTVOn = false;
            
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
            }
            
            if (screenRenderer != null)
            {
                screenRenderer.material.DisableKeyword("_EMISSION");
            }
            
            GameManager.Instance.UIManager.ShowNotification("TV turned off.", 1f);
        }
        
        private void ChangeChannel(int index)
        {
            if (index >= 0 && index < channels.Count)
            {
                currentChannelIndex = index;
                PlayCurrentChannel();
                GameManager.Instance.UIManager.ShowNotification($"Now watching: {channels[index].name}", 2f);
            }
        }
        
        private void PlayCurrentChannel()
        {
            if (videoPlayer != null && channels[currentChannelIndex].videoClip != null)
            {
                videoPlayer.clip = channels[currentChannelIndex].videoClip;
                videoPlayer.Play();
            }
            
            // Channel-specific effects
            var channel = channels[currentChannelIndex];
            if (channel.isNews)
            {
                // Chance to reveal world info
                if (Random.value < 0.3f)
                {
                    GameManager.Instance.UIManager.ShowNotification("News: Police activity increased near bank district.", 4f);
                }
            }
        }
        
        public void SetChannelVideo(int index, VideoClip clip)
        {
            if (index >= 0 && index < channels.Count)
            {
                channels[index].videoClip = clip;
            }
        }
        
        [System.Serializable]
        public class TVChannel
        {
            public string name;
            public string description;
            public VideoClip videoClip;
            public bool isNews = false;
        }
    }
}