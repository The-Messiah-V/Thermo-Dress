using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ThermoDress;

[HarmonyPatch(typeof(Pawn), "GetGizmos")]
public static class ThermoGizmo
{
	public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
	{
		foreach (Gizmo item in __result)
		{
			yield return item;
		}
		if (!__instance.IsColonistPlayerControlled || __instance.outfits == null || !ThermoUtil.Applies(__instance))
		{
			yield break;
		}
		ThermoTracker t = Current.Game.GetComponent<ThermoTracker>();
		if (t != null)
		{
			yield return (Gizmo)new Command_Toggle
			{
				defaultLabel = "Thermo Dress",
				defaultDesc = "When on, this colonist undresses (Nudist apparel policy) where it is warm and puts their normal outfit back on when it cools down. If they still get hypothermia, they grab the warmest clothes available. Turn off to exclude this colonist.",
				icon = (Texture)(object)ThermoTex.Button,
				isActive = () => !t.IsExcluded(__instance),
				toggleAction = () =>
				{
					t.SetExcluded(__instance, !t.IsExcluded(__instance));
				}
			};
		}
	}
}
