using System;
using System.Collections.Generic;
using DG.Tweening;
using Grumpyface;
using UnityEngine;

public class ConeTargetSystemGraphic : MonoBehaviour, IPoolable
{
	public Projector projector;

	public float rotateSpeed;

	public Color highlightColor = new Color(1f, 1f, 1f, 0.5f);

	private List<ITargetable> highlightedEnemies;

	private List<(BaseCharacter.FillTween tintTween, BaseCharacter character)> activeHighlightTweens;

	public void Init(float projectorAngle, float length, bool instantExtend = false)
	{
		if (projector != null && projector.material != null)
		{
			UTLAssetManager.FixProjectorMaterial(projector.material);
		}
		activeHighlightTweens = new List<(BaseCharacter.FillTween, BaseCharacter)>();
		projector.fieldOfView = projectorAngle;
		projector.farClipPlane = projector.nearClipPlane;
		if (instantExtend)
		{
			projector.farClipPlane = length;
			return;
		}
		DOTween.To(() => projector.farClipPlane, (float x) =>
		{
			projector.farClipPlane = x;
		}, length, 0.5f).OnComplete(UpdateHighlightedEnemies);
	}

	public void SetDirection(Vector3 dir, bool instant = false, bool updateHighlights = true)
	{
		Debug.DrawRay(base.transform.position, dir * 10f, Color.magenta, 10f);
		float y = 0f - Mathf.Atan2(dir.z, dir.x) * 57.29578f + 90f;
		for (int i = 0; i < activeHighlightTweens.Count; i++)
		{
			activeHighlightTweens[i].tintTween.tween.Pause();
		}
		if (!instant)
		{
			base.transform.DOKill();
			base.transform.DORotate(new Vector3(0f, y, 0f), rotateSpeed).SetEase(Ease.OutBack).SetSpeedBased()
				.OnComplete(UpdateHighlightedEnemies);
			return;
		}
		base.transform.rotation = Quaternion.Euler(0f, y, 0f);
		if (updateHighlights)
		{
			UpdateHighlightedEnemies();
		}
	}

	private void UpdateHighlightedEnemies()
	{
		highlightedEnemies = GetEnemiesInBounds();
		for (int i = 0; i < highlightedEnemies.Count; i++)
		{
			BaseCharacter enemy = highlightedEnemies[i] as BaseCharacter;
			if (!(enemy != null))
			{
				continue;
			}
			(BaseCharacter.FillTween, BaseCharacter) tuple = activeHighlightTweens.Find(((BaseCharacter.FillTween tintTween, BaseCharacter character) x) => x.character == enemy);
			if (tuple.Item2 == null)
			{
				enemy.FillColor = new Color(1f, 1f, 1f, 0f);
				Tweener fillTween = DOTween.To(() => enemy.FillColor, (Color x) =>
				{
					enemy.FillColor = x;
				}, highlightColor, 0.33f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.Linear);
				BaseCharacter.FillTween item = enemy.AddFillTween(fillTween, BaseCharacter.FillTween.TweenType.Targeting, "ConeTargetingTintTween");
				activeHighlightTweens.Add((item, enemy));
			}
			else if (!tuple.Item1.tween.IsPlaying() && tuple.Item1 == enemy.curFillTween)
			{
				tuple.Item1.tween.Play();
			}
		}
		for (int num = activeHighlightTweens.Count - 1; num >= 0; num--)
		{
			(BaseCharacter.FillTween, BaseCharacter) tuple2 = activeHighlightTweens[num];
			if (!highlightedEnemies.Contains(tuple2.Item2))
			{
				tuple2.Item2.RemoveFillTween(tuple2.Item1);
				tuple2.Item2.FillColor = new Color(1f, 1f, 1f, 0f);
				activeHighlightTweens.RemoveAt(num);
			}
		}
	}

	public List<ITargetable> GetEnemiesInBounds()
	{
		List<BaseCharacter> list = new List<BaseCharacter>(GameController.Instance.battleController.enemies);
		list.AddRange(GameController.Instance.battleController.neutralEnemies);
		List<ITargetable> list2 = new List<ITargetable>();
		Vector3 forward = base.transform.forward;
		float num = Mathf.Atan2(forward.z, forward.x) * 57.29578f;
		float num2 = projector.fieldOfView / 2f;
		float f = (num - num2 + 90f) * ((float)Math.PI / 180f);
		float f2 = (num + num2 - 90f) * ((float)Math.PI / 180f);
		Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
		Vector3 vector2 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
		DebugExtension.DebugArrow(base.transform.position, vector, Color.yellow);
		DebugExtension.DebugArrow(base.transform.position, vector2, Color.cyan);
		Plane plane = new Plane(vector, base.transform.position);
		Plane plane2 = new Plane(vector2, base.transform.position);
		int num3 = 4;
		Vector3[] array = new Vector3[num3];
		Vector3 vector3 = default;
		for (int i = 0; i < list.Count; i++)
		{
			BaseCharacter baseCharacter = list[i];
			if (!baseCharacter.IsTargetable || baseCharacter.StatusEffectManager.HasStatusEffect(StatusEffectName.Untargetable))
			{
				continue;
			}
			BoxCollider component = baseCharacter.GetComponent<BoxCollider>();
			Bounds bounds = component.bounds;
			bounds.size = new Vector3(bounds.size.x, bounds.size.y, component.size.z);
			Vector3 center = bounds.center;
			Vector3 extents = bounds.extents;
			vector3.Set(extents.x, 0f - extents.y, extents.z);
			array[0] = center + vector3;
			vector3.Set(extents.x, 0f - extents.y, 0f - extents.z);
			array[1] = center + vector3;
			vector3.Set(0f - extents.x, 0f - extents.y, 0f - extents.z);
			array[2] = center + vector3;
			vector3.Set(0f - extents.x, 0f - extents.y, extents.z);
			array[3] = center + vector3;
			for (int j = 0; j < num3; j++)
			{
				Vector3 vector4 = array[j];
				DebugExtension.DebugWireSphere(vector4, Color.yellow, 1f, 10f);
				if (plane.GetSide(vector4) && plane2.GetSide(vector4))
				{
					list2.Add(baseCharacter);
					break;
				}
			}
		}
		return list2;
	}

	public List<ITargetable> GetAlliesInBounds()
	{
		List<BaseCharacter> battlePartyInBattle = GameController.Instance.battleController.battlePartyInBattle;
		List<ITargetable> list = new List<ITargetable>();
		Vector3 forward = base.transform.forward;
		float num = Mathf.Atan2(forward.z, forward.x) * 57.29578f;
		float num2 = projector.fieldOfView / 2f;
		float f = (num - num2 + 90f) * ((float)Math.PI / 180f);
		float f2 = (num + num2 - 90f) * ((float)Math.PI / 180f);
		Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
		Vector3 vector2 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
		DebugExtension.DebugArrow(base.transform.position, vector, Color.yellow);
		DebugExtension.DebugArrow(base.transform.position, vector2, Color.cyan);
		Plane plane = new Plane(vector, base.transform.position);
		Plane plane2 = new Plane(vector2, base.transform.position);
		int num3 = 4;
		Vector3[] array = new Vector3[num3];
		Vector3 vector3 = default;
		for (int i = 0; i < battlePartyInBattle.Count; i++)
		{
			BaseCharacter baseCharacter = battlePartyInBattle[i];
			if (!baseCharacter.IsTargetable || baseCharacter.StatusEffectManager.HasStatusEffect(StatusEffectName.Untargetable))
			{
				continue;
			}
			BoxCollider component = baseCharacter.GetComponent<BoxCollider>();
			Bounds bounds = component.bounds;
			bounds.size = new Vector3(bounds.size.x, bounds.size.y, component.size.z);
			Vector3 center = bounds.center;
			Vector3 extents = bounds.extents;
			vector3.Set(extents.x, 0f - extents.y, extents.z);
			array[0] = center + vector3;
			vector3.Set(extents.x, 0f - extents.y, 0f - extents.z);
			array[1] = center + vector3;
			vector3.Set(0f - extents.x, 0f - extents.y, 0f - extents.z);
			array[2] = center + vector3;
			vector3.Set(0f - extents.x, 0f - extents.y, extents.z);
			array[3] = center + vector3;
			for (int j = 0; j < num3; j++)
			{
				Vector3 vector4 = array[j];
				DebugExtension.DebugWireSphere(vector4, Color.yellow, 1f, 10f);
				if (plane.GetSide(vector4) && plane2.GetSide(vector4))
				{
					list.Add(baseCharacter);
					break;
				}
			}
		}
		return list;
	}

	public void ResetObject()
	{
		for (int num = activeHighlightTweens.Count - 1; num >= 0; num--)
		{
			(BaseCharacter.FillTween, BaseCharacter) tuple = activeHighlightTweens[num];
			tuple.Item2.RemoveFillTween(tuple.Item1);
			tuple.Item2.FillColor = new Color(1f, 1f, 1f, 0f);
			activeHighlightTweens.RemoveAt(num);
		}
		highlightedEnemies = null;
		activeHighlightTweens = null;
	}
}
