using System.Collections.Generic;
using UnityEngine;

public class SharedMaterialReinstantiater : MonoBehaviour
{
	private static readonly Dictionary<Material, Material> cache = new Dictionary<Material, Material>();

	private void Awake()
	{
		Renderer component = GetComponent<Renderer>();
		if (!(component != null))
		{
			return;
		}
		Material[] sharedMaterials = component.sharedMaterials;
		Material[] array = new Material[sharedMaterials.Length];
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			Material value = null;
			if (sharedMaterials[i] != null && !cache.TryGetValue(sharedMaterials[i], out value))
			{
				Debug.Log("Found new material " + sharedMaterials[i].name);
				value = new Material(sharedMaterials[i]);
				cache.Add(sharedMaterials[i], value);
			}
			array[i] = value;
		}
		component.sharedMaterials = array;
	}

	public static Material AddMaterialToCache(Material sharedMaterial)
	{
		if (sharedMaterial == null)
		{
			return null;
		}
		if (cache.ContainsValue(sharedMaterial))
		{
			return sharedMaterial;
		}
		if (!cache.ContainsKey(sharedMaterial))
		{
			Material material = new Material(sharedMaterial);
			cache.Add(sharedMaterial, material);
			Debug.Log("Added new cached material " + sharedMaterial.name);
			return material;
		}
		return cache[sharedMaterial];
	}

	public static Material GetCachedMaterial(Material sharedMaterial)
	{
		if (sharedMaterial == null)
		{
			return null;
		}
		if (cache.ContainsKey(sharedMaterial))
		{
			return cache[sharedMaterial];
		}
		if (cache.ContainsValue(sharedMaterial))
		{
			return sharedMaterial;
		}
		return AddMaterialToCache(sharedMaterial);
	}

	public static void ClearCache()
	{
		if (cache.Count <= 0)
		{
			return;
		}
		foreach (Material value in cache.Values)
		{
			Object.Destroy(value);
		}
		cache.Clear();
	}
}
