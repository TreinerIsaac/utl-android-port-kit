using Grumpyface;
using UnityEngine;

public class GroundTarget : MonoBehaviour, IPoolable
{
	[SerializeField]
	private Projector _projector;

	private Color originalColor;

	public Projector projector => _projector;

	public Material materialInst { get; private set; }

	public Color color
	{
		get
		{
			return materialInst.color;
		}
		set
		{
			materialInst.color = value;
		}
	}

	private void Awake()
	{
		if (_projector == null)
		{
			_projector = GetComponentInChildren<Projector>();
		}
		UTLAssetManager.FixProjectorMaterial(_projector.material);
		materialInst = new Material(_projector.material);
		UTLAssetManager.FixProjectorMaterial(materialInst);
		_projector.material = materialInst;
		originalColor = materialInst.color;
	}

	private void OnDestroy()
	{
		Object.Destroy(materialInst);
		materialInst = null;
	}

	public void ResetObject()
	{
		materialInst.color = originalColor;
	}
}
