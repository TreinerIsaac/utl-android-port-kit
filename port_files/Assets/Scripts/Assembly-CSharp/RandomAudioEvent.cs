using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Audio Events/Random")]
public class RandomAudioEvent : AudioEvent
{
	[Serializable]
	public struct RandomEntry
	{
		public int weight;

		public AudioClip clip;

		public float delay;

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

		public void Reset()
		{
			weight = 50;
			volume.minValue = (volume.maxValue = 1f);
			pitch.minValue = (pitch.maxValue = 1f);
			stereoPan.minValue = (stereoPan.maxValue = 0f);
			spatialBlend = 0f;
			soundSettings3D.dopplerLevel = 1f;
			soundSettings3D.spread = 0f;
			soundSettings3D.volumeRolloff = AudioRolloffMode.Logarithmic;
			soundSettings3D.minDistance = 15f;
			soundSettings3D.maxDistance = 500f;
		}
	}

	public MixerGroup mixerGroup;

	[HideInInspector]
	public RandomEntry[] entries;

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
		if (entries.Length == 0)
		{
			return;
		}
		RandomEntry randomEntry = default;
		int num = 0;
		int num2 = entries.Length;
		for (int i = 0; i < num2; i++)
		{
			num += entries[i].weight;
		}
		float num3 = UnityEngine.Random.Range(0, num);
		float num4 = 0f;
		for (int j = 0; j < num2; j++)
		{
			if (entries[j].weight != 0)
			{
				num4 += (float)entries[j].weight;
				if (num3 <= num4)
				{
					randomEntry = entries[j];
					break;
				}
			}
		}
		if (randomEntry.clip != null)
		{
			if (randomEntry.clip.loadState == AudioDataLoadState.Unloaded)
			{
				randomEntry.clip.LoadAudioData();
			}
			source.clip = randomEntry.clip;
			source.outputAudioMixerGroup = MixerGroup;
			source.volume = UnityEngine.Random.Range(randomEntry.volume.minValue, randomEntry.volume.maxValue);
			source.pitch = UnityEngine.Random.Range(randomEntry.pitch.minValue, randomEntry.pitch.maxValue);
			source.panStereo = UnityEngine.Random.Range(randomEntry.stereoPan.minValue, randomEntry.stereoPan.maxValue);
			source.spatialBlend = randomEntry.spatialBlend;
			source.ignoreListenerPause = randomEntry.ignoreListenerPause;
			source.dopplerLevel = randomEntry.soundSettings3D.dopplerLevel;
			source.spread = randomEntry.soundSettings3D.spread;
			source.rolloffMode = randomEntry.soundSettings3D.volumeRolloff;
			source.minDistance = randomEntry.soundSettings3D.minDistance;
			source.maxDistance = randomEntry.soundSettings3D.maxDistance;
			source.PlayDelayed(delay + randomEntry.delay);
		}
	}

	public void Play(AudioSource source, RandomEntry entry)
	{
		if (entry.clip != null)
		{
			if (entry.clip.loadState == AudioDataLoadState.Unloaded)
			{
				entry.clip.LoadAudioData();
			}
			source.clip = entry.clip;
			source.outputAudioMixerGroup = MixerGroup;
			source.volume = UnityEngine.Random.Range(entry.volume.minValue, entry.volume.maxValue);
			source.pitch = UnityEngine.Random.Range(entry.pitch.minValue, entry.pitch.maxValue);
			source.panStereo = UnityEngine.Random.Range(entry.stereoPan.minValue, entry.stereoPan.maxValue);
			source.spatialBlend = entry.spatialBlend;
			source.dopplerLevel = entry.soundSettings3D.dopplerLevel;
			source.spread = entry.soundSettings3D.spread;
			source.rolloffMode = entry.soundSettings3D.volumeRolloff;
			source.minDistance = entry.soundSettings3D.minDistance;
			source.maxDistance = entry.soundSettings3D.maxDistance;
			source.Play();
		}
	}
}
