using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Audio Events/Simple")]
public class SimpleAudioEvent : AudioEvent
{
	public AudioClip clip;

	public MixerGroup mixerGroup;

	public bool loop;

	[MinMaxRange(0, 1)]
	public RangedFloat volume;

	[MinMaxRange(0, 3)]
	public RangedFloat pitch;

	[MinMaxRange(-1, 1)]
	public RangedFloat stereoPan;

	[Range(0f, 1f)]
	public float spatialBlend;

	public SoundSettings3D soundSettings3D;

	public bool ignoreListenerPause;

	[NonSerialized]
	private bool hasResolved;

	private MixerGroup MixerGroup
	{
		get
		{
			if (!hasResolved)
			{
				mixerGroup.Resolve();
				hasResolved = true;
			}
			return mixerGroup;
		}
	}

	private void OnEnable()
	{
		if (Application.isPlaying && !hasResolved)
		{
			mixerGroup.Resolve();
			hasResolved = true;
		}
	}

	public override void Play(AudioSource source, float delay = 0f)
	{
		if (clip != null)
		{
			if (clip.loadState == AudioDataLoadState.Unloaded)
			{
				clip.LoadAudioData();
			}
			source.loop = loop;
			source.clip = clip;
			source.outputAudioMixerGroup = MixerGroup;
			source.volume = UnityEngine.Random.Range(volume.minValue, volume.maxValue);
			source.pitch = UnityEngine.Random.Range(pitch.minValue, pitch.maxValue);
			source.panStereo = UnityEngine.Random.Range(stereoPan.minValue, stereoPan.maxValue);
			source.spatialBlend = spatialBlend;
			source.ignoreListenerPause = ignoreListenerPause;
			source.dopplerLevel = soundSettings3D.dopplerLevel;
			source.spread = soundSettings3D.spread;
			source.rolloffMode = soundSettings3D.volumeRolloff;
			source.minDistance = soundSettings3D.minDistance;
			source.maxDistance = soundSettings3D.maxDistance;
			source.PlayDelayed(delay);
		}
	}
}
