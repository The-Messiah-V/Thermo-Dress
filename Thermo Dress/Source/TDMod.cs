using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ThermoDress;

public class TDMod : Mod
{
	public static TDSettings S;

	public TDMod(ModContentPack c)
		: base(c)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		S = ((Mod)this).GetSettings<TDSettings>();
		new Harmony("Volomon.ThermoDress").PatchAll();
	}

	public override string SettingsCategory()
	{
		return "Thermo Dress";
	}

	private static void Tip(Listing_Standard l, float y, string tip)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		TooltipHandler.TipRegion(new Rect(0f, y, ((Listing)l).ColumnWidth, ((Listing)l).CurHeight - y), new TipSignal(tip));
	}

	public override void DoSettingsWindowContents(Rect r)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected Obj, but got Unknown
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		Listing_Standard val = new Listing_Standard();
		((Listing)val).Begin(r);
		val.Label("Colonists take their clothes off when the spot they are in is warm (they switch to a \"Nudist\" apparel policy, made automatically), and put their normal outfit back on when it cools down. If one still gets hypothermia, they grab the warmest clothes on the map. Not used during raids, while drafted, downed or in a mental break. Each colonist also gets a Thermo Dress button to opt them out.", -1f, (TipSignal?)null);
		((Listing)val).Gap(8f);
		float curHeight = ((Listing)val).CurHeight;
		if (val.RadioButton("Auto: only for colonists whose faith requires them to be fully nude", S.mode == 0, 0f, (string)null, (float?)null))
		{
			S.mode = 0;
		}
		Tip(val, curHeight, "Thermo Dress only runs for colonists whose faith says they must be fully nude. Everyone else is left alone. Without Ideology nobody has that rule, so pick On instead.");
		curHeight = ((Listing)val).CurHeight;
		if (val.RadioButton("On for every colonist", S.mode == 1, 0f, (string)null, (float?)null))
		{
			S.mode = 1;
		}
		Tip(val, curHeight, "Thermo Dress runs for all colonists, whatever their faith.");
		curHeight = ((Listing)val).CurHeight;
		if (val.RadioButton("Off", S.mode == 2, 0f, (string)null, (float?)null))
		{
			S.mode = 2;
		}
		Tip(val, curHeight, "Thermo Dress does nothing. Anyone it undressed gets their normal outfit back.");
		((Listing)val).Gap(8f);
		curHeight = ((Listing)val).CurHeight;
		val.CheckboxLabeled("If hypothermia sets in anyway, grab the warmest clothes on the map (ignores apparel policy)", ref S.grabWarmestOnHypothermia, (string)null, 0f, 1f);
		Tip(val, curHeight, "A safety net. If a colonist starts freezing, they go put on the warmest clothes they can reach, even ones their outfit does not allow.");
		curHeight = ((Listing)val).CurHeight;
		val.Label("Undress at or above: " + GenText.ToStringTemperature(S.warmThresholdC, "F0"), -1f, (TipSignal?)null);
		S.warmThresholdC = val.Slider(S.warmThresholdC, 10f, 35f);
		Tip(val, curHeight, "Colonists strip once the spot they are standing in is at least this warm.");
		curHeight = ((Listing)val).CurHeight;
		val.Label("Dress again once it drops to: " + GenText.ToStringTemperature(S.warmThresholdC - S.hysteresisC, "F0") + " (a " + GenText.ToStringTemperatureOffset(S.hysteresisC, "F0") + " buffer so they don't keep changing)", -1f, (TipSignal?)null);
		S.hysteresisC = val.Slider(S.hysteresisC, 1f, 10f);
		Tip(val, curHeight, "They only get dressed again once it is this much colder than the undress temperature, so they are not changing back and forth all day.");
		curHeight = ((Listing)val).CurHeight;
		val.Label("Nudist apparel policy name:", -1f, (TipSignal?)null);
		S.nudistPolicyName = val.TextEntry(S.nudistPolicyName, 1);
		Tip(val, curHeight, "The name of the apparel policy colonists are switched to when they undress. It gets made for you if it does not exist.");
		((Listing)val).Gap(8f);
		curHeight = ((Listing)val).CurHeight;
		val.CheckboxLabeled("Gear up when the base is attacked", ref S.gearUpOnThreat, (string)null, 0f, 1f);
		Tip(val, curHeight, "When raiders, mechanoids, manhunting animals or anything else hostile is attacking the base, colonists using Thermo Dress go put on the best armor they can reach and grab the best weapon for whichever skill is higher, Melee or Shooting. Once the last threat is gone, the armor comes off again and the normal Thermo Dress rules take over. Colonists who can't do violence are skipped.");
		if (S.gearUpOnThreat)
		{
			curHeight = ((Listing)val).CurHeight;
			val.Label("Minimum Melee or Shooting skill to gear up: " + S.minCombatSkill, -1f, (TipSignal?)null);
			S.minCombatSkill = Mathf.RoundToInt(val.Slider((float)S.minCombatSkill, 0f, 20f));
			Tip(val, curHeight, "Only colonists with at least this much skill in Melee or Shooting gear up. Everyone below it stays as they are.");
		}
		((Listing)val).End();
	}
}
