using UnityEngine;
using Assets.Scripts.UI.Localization;

public class InteractableShrineMagnet : BaseInteractable
{
	public GameObject minimapIcon;

	public GameObject shrineIcon;

	private bool done;

	public GameObject interactFx;

	public static string debugName = "Magnet Shrines";

	private void OnEnable()
	{
		OpenBonkMinimapMarkers.Register(transform, new Color(0.34f, 0.68f, 1f, 1f));
	}

	private void OnDisable()
	{
		OpenBonkMinimapMarkers.Unregister(transform);
	}

	public override bool Interact()
	{
		if (done) return false;
		done = true;
		interactFx.SetActive(true);
		PickupManager.Instance.PickupAllXp();
		IOSRunSaveManager.RecordConsumedInteractable(this);
		Destroy(minimapIcon);
		Destroy(shrineIcon);
		Destroy(this);
		return true;
	}

	public override void RestoreConsumed()
	{
		done = true;
		if (minimapIcon != null) Destroy(minimapIcon);
		if (shrineIcon != null) Destroy(shrineIcon);
		Destroy(this);
	}

	public override string GetInteractString()
	{
		return LocalizationUtility.GetLocalizedString("Game_Interactables", "SHRINE_MAGNET");
	}

	public override bool ShowInDebug()
	{
		return true;
	}

	public override string GetDebugName()
	{
		return debugName;
	}
}
