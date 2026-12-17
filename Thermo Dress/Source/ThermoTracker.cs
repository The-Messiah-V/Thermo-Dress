using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ThermoDress;

public class ThermoTracker(Game g) : GameComponent
{
	private HashSet<Pawn> excluded = new HashSet<Pawn>();

	private Dictionary<Pawn, ApparelPolicy> original = new Dictionary<Pawn, ApparelPolicy>();

	private Dictionary<Pawn, int> lastSwitch = new Dictionary<Pawn, int>();

	private HashSet<Apparel> forcedByUs = new HashSet<Apparel>();

	private HashSet<Apparel> combatGear = new HashSet<Apparel>();

	private List<Pawn> tmpP;

	private List<Pawn> tmpP2;

	private List<ApparelPolicy> tmpO;

	private List<int> tmpI;

	public bool IsExcluded(Pawn p)
	{
		return excluded.Contains(p);
	}

	public void SetExcluded(Pawn p, bool ex)
	{
		if (!ex)
		{
			excluded.Remove(p);
			return;
		}
		excluded.Add(p);
		Release(p, Find.TickManager.TicksGame);
	}

	private bool HasCombatGear(Pawn p)
	{
		if (combatGear.Count > 0 && p.apparel != null)
		{
			return GenCollection.Any<Apparel>(p.apparel.WornApparel, (Predicate<Apparel>)combatGear.Contains);
		}
		return false;
	}

	private void EndCombat(Pawn p, int now)
	{
		foreach (Apparel item in p.apparel.WornApparel.ToList())
		{
			if (combatGear.Remove(item))
			{
				Pawn_OutfitTracker outfits = p.outfits;
				if (outfits != null)
				{
					outfits.forcedHandler.SetForced(item, false);
				}
			}
		}
		lastSwitch.Remove(p);
		Reoptimize(p, now);
	}

	private static bool Busy(Pawn p)
	{
		if (p.CurJobDef != JobDefOf.Wear)
		{
			return p.CurJobDef == JobDefOf.Equip;
		}
		return true;
	}

	private void GearUp(Pawn p, int now)
	{
		if (p.Dead || p.Downed || p.Drafted || p.InMentalState || p.apparel == null || p.equipment == null || p.skills == null || p.WorkTagIsDisabled((WorkTags)8) || Busy(p) || p.health.hediffSet.BleedRateTotal > 0f || HealthAIUtility.ShouldSeekMedicalRest(p) || p.health.HasHediffsNeedingTend(false) || RestUtility.InBed(p))
		{
			return;
		}
		int level = p.skills.GetSkill(SkillDefOf.Melee).Level;
		int level2 = p.skills.GetSkill(SkillDefOf.Shooting).Level;
		if (Mathf.Max(level, level2) >= TDMod.S.minCombatSkill)
		{
			RestoreOriginal(p, now);
			if (!TryEquipWeapon(p, level > level2))
			{
				TryWearArmor(p);
			}
		}
	}

	private static float Armor(Apparel a)
	{
		return StatExtension.GetStatValue((Thing)(object)a, StatDefOf.ArmorRating_Sharp, true, -1) + 0.5f * StatExtension.GetStatValue((Thing)(object)a, StatDefOf.ArmorRating_Blunt, true, -1);
	}

	private void TryWearArmor(Pawn p)
	{
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		BodyDef body = p.RaceProps.body;
		foreach (Apparel a in (from x in ((Thing)p).Map.listerThings.ThingsInGroup((ThingRequestGroup)18).OfType<Apparel>()
			where ((Thing)x).Spawned && !ForbidUtility.IsForbidden((Thing)(object)x, p) && Armor(x) > 0.05f && ApparelUtility.HasPartsToWear(p, ((Thing)x).def) && EquipmentUtility.CanEquip((Thing)(object)x, p) && !FireUtility.IsBurning((Thing)(object)x)
			select x).OrderByDescending(Armor))
		{
			float num = p.apparel.WornApparel.Where((Apparel w) => !ApparelUtility.CanWearTogether(((Thing)w).def, ((Thing)a).def, body)).Sum((Func<Apparel, float>)Armor);
			if (Armor(a) <= num + 0.05f || GenCollection.Any<Apparel>(p.apparel.WornApparel, (Predicate<Apparel>)((Apparel w) => !ApparelUtility.CanWearTogether(((Thing)w).def, ((Thing)a).def, body) && p.apparel.IsLocked(w))) || !ReservationUtility.CanReserveAndReach(p, new LocalTargetInfo((Thing)(object)a), (PathEndMode)3, (Danger)2, 1, -1, (ReservationLayerDef)null, false))
			{
				continue;
			}
			Job val = JobMaker.MakeJob(JobDefOf.Wear, new LocalTargetInfo((Thing)(object)a));
			val.playerForced = true;
			if (p.jobs.TryTakeOrderedJob(val, (JobTag?)JobTag.Misc, false))
			{
				combatGear.Add(a);
				Pawn_OutfitTracker outfits = p.outfits;
				if (outfits != null)
				{
					outfits.forcedHandler.SetForced(a, true);
				}
			}
			return;
		}
		foreach (Apparel item in p.apparel.WornApparel)
		{
			if (Armor(item) > 0.05f && !p.outfits.forcedHandler.IsForced(item))
			{
				combatGear.Add(item);
				p.outfits.forcedHandler.SetForced(item, true);
			}
		}
	}

	private static float MeleeScore(Thing w)
	{
		return StatExtension.GetStatValue(w, StatDefOf.MeleeWeapon_AverageDPS, true, -1);
	}

	private static float RangedScore(Thing w)
	{
		List<VerbProperties> verbs = w.def.Verbs;
		VerbProperties val = ((verbs != null) ? GenCollection.FirstOrDefault<VerbProperties>(verbs, (Predicate<VerbProperties>)((VerbProperties x) => x.defaultProjectile != null)) : null);
		if (val == null)
		{
			return 0f;
		}
		float num = val.defaultProjectile.projectile.GetDamageAmount(w, (StringBuilder)null) * Mathf.Max(1, val.burstShotCount);
		float num2 = val.warmupTime + StatExtension.GetStatValue(w, StatDefOf.RangedWeapon_Cooldown, true, -1) + (float)((val.burstShotCount - 1) * val.ticksBetweenBurstShots) / 60f;
		float num3 = (StatExtension.GetStatValue(w, StatDefOf.AccuracyShort, true, -1) + StatExtension.GetStatValue(w, StatDefOf.AccuracyMedium, true, -1)) / 2f;
		if (!(num2 <= 0f))
		{
			return num / num2 * num3;
		}
		return 0f;
	}

	private static bool Fits(Thing w, bool melee)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Invalid comparison between Unknown and I4
		if ((int)w.def.equipmentType == 1 && !w.def.IsStuff && w.def.HasComp(typeof(CompEquippable)))
		{
			if (!melee)
			{
				return w.def.IsRangedWeapon;
			}
			return w.def.IsMeleeWeapon;
		}
		return false;
	}

	// ---- melee comparison: natural attacks (body, claws/bite from genes or implants as hediffs, apparel, mutant) vs. with a weapon ----
	private static List<Verb> NaturalMeleeVerbs(Pawn p)
	{
		List<Verb> list = new List<Verb>();
		void Add(IEnumerable<Verb> src)
		{
			if (src == null) return;
			foreach (Verb v in src)
			{
				try { if (v != null && v.IsMeleeAttack && v.IsStillUsableBy(p)) list.Add(v); } catch { }
			}
		}
		Add(p.verbTracker?.AllVerbs);
		if (p.apparel != null)
		{
			foreach (Apparel a in p.apparel.WornApparel) Add(a.GetComp<CompEquippable>()?.AllVerbs);
		}
		Add(p.health?.hediffSet?.GetHediffsVerbs());
		if (ModsConfig.AnomalyActive && p.IsMutant) Add(p.mutant?.AllVerbs);
		return list;
	}

	// Expected melee damage per second using the game's own attack-selection rules
	// (attacks within 95% of the best share 75% of swings, mid ones share 25%, weak ones are never used).
	private static float MeleeDps(Pawn p, List<Verb> natural, Thing weapon)
	{
		try
		{
			List<Verb> verbs = new List<Verb>(natural);
			List<Verb> wv = weapon?.TryGetComp<CompEquippable>()?.AllVerbs;
			if (wv != null) verbs.AddRange(wv.Where((Verb v) => v != null && v.IsMeleeAttack));
			if (verbs.Count == 0) return 0f;
			float[] init = new float[verbs.Count];
			float top = 0f;
			for (int i = 0; i < verbs.Count; i++)
			{
				init[i] = VerbUtility.InitialVerbWeight(verbs[i], p);
				if (init[i] > top) top = init[i];
			}
			if (top <= 0f) return 0f;
			VerbSelectionCategory[] cat = new VerbSelectionCategory[verbs.Count];
			int best = 0, mid = 0;
			for (int i = 0; i < verbs.Count; i++)
			{
				cat[i] = (init[i] >= top * 0.95f) ? VerbSelectionCategory.Best : ((init[i] < top * 0.25f) ? VerbSelectionCategory.Worst : VerbSelectionCategory.Mid);
				if (cat[i] == VerbSelectionCategory.Best) best++; else if (cat[i] == VerbSelectionCategory.Mid) mid++;
			}
			float wSum = 0f, dmg = 0f, cd = 0f;
			for (int i = 0; i < verbs.Count; i++)
			{
				float w = (cat[i] == VerbSelectionCategory.Worst) ? 0f : ((cat[i] == VerbSelectionCategory.Best) ? (0.75f / (float)best) : (0.25f / (float)mid));
				if (w <= 0f) continue;
				wSum += w;
				dmg += w * verbs[i].verbProps.AdjustedMeleeDamageAmount(verbs[i], p);
				cd += w * (float)verbs[i].verbProps.AdjustedCooldownTicks(verbs[i], p);
			}
			if (wSum <= 0f || cd <= 0f) return 0f;
			return (dmg / wSum) / (cd / wSum / 60f);
		}
		catch
		{
			return (weapon != null) ? MeleeScore(weapon) : 0f;
		}
	}

	private bool TryEquipWeapon(Pawn p, bool melee)
	{
		ThingWithComps primary = p.equipment.Primary;
		Func<Thing, float> func;
		float num;
		if (melee)
		{
			List<Verb> natural = NaturalMeleeVerbs(p);
			float unarmed = MeleeDps(p, natural, null);
			bool holdingMelee = primary != null && Fits((Thing)(object)primary, true);
			float current = holdingMelee ? MeleeDps(p, natural, (Thing)(object)primary) : 0f;
			if (holdingMelee && unarmed > current * 1.05f && p.inventory != null)
			{
				// their own attacks (claws, bite, etc.) beat this weapon: put it away and fight unarmed
				p.equipment.TryTransferEquipmentToContainer(primary, p.inventory.innerContainer);
				current = 0f;
			}
			num = Mathf.Max(unarmed, current);
			Dictionary<Thing, float> cache = new Dictionary<Thing, float>();
			func = delegate(Thing t)
			{
				if (!cache.TryGetValue(t, out var value))
				{
					value = MeleeDps(p, natural, t);
					cache[t] = value;
				}
				return value;
			};
		}
		else
		{
			func = RangedScore;
			num = ((primary != null && Fits((Thing)(object)primary, false)) ? RangedScore((Thing)(object)primary) : 0f);
		}
		foreach (Thing item in (from x in ((Thing)p).Map.listerThings.ThingsInGroup((ThingRequestGroup)17)
			where x.Spawned && Fits(x, melee) && !ForbidUtility.IsForbidden(x, p) && !FireUtility.IsBurning(x) && EquipmentUtility.CanEquip(x, p)
			select x).OrderByDescending(func))
		{
			if (func(item) <= num * 1.05f)
			{
				return false;
			}
			if (ReservationUtility.CanReserveAndReach(p, new LocalTargetInfo(item), (PathEndMode)3, (Danger)2, 1, -1, (ReservationLayerDef)null, false))
			{
				Job val = JobMaker.MakeJob(JobDefOf.Equip, new LocalTargetInfo(item));
				val.playerForced = true;
				return p.jobs.TryTakeOrderedJob(val, (JobTag?)JobTag.Misc, false);
			}
		}
		return false;
	}

	private void Release(Pawn p, int now)
	{
		RestoreOriginal(p, now);
		Pawn_ApparelTracker apparel = p.apparel;
		foreach (Apparel item in ((apparel == null) ? null : apparel.WornApparel?.ToList()) ?? new List<Apparel>())
		{
			if (forcedByUs.Remove(item))
			{
				p.outfits.forcedHandler.SetForced(item, false);
			}
		}
	}

	public override void GameComponentTick()
	{
		int ticksGame = Find.TickManager.TicksGame;
		if (ticksGame % 250 != 0)
		{
			return;
		}
		foreach (Map map in Find.Maps)
		{
			bool flag = GenHostility.AnyHostileActiveThreatToPlayer(map, false, false);
			foreach (Pawn item in map.mapPawns.FreeColonistsSpawned.ToList())
			{
				if (!flag && HasCombatGear(item))
				{
					EndCombat(item, ticksGame);
				}
				if (!ThermoUtil.Applies(item))
				{
					if (original.ContainsKey(item))
					{
						Release(item, ticksGame);
					}
					continue;
				}
				if (flag && TDMod.S.gearUpOnThreat && !excluded.Contains(item))
				{
					GearUp(item, ticksGame);
				}
				Handle(item, ticksGame);
			}
		}
	}

	private void Handle(Pawn p, int now)
	{
		if (excluded.Contains(p) || p.Dead || p.Downed || p.Drafted || p.InMentalState || p.outfits == null || p.apparel == null)
		{
			return;
		}
		TDSettings s = TDMod.S;
		if (p.health.hediffSet.HasHediff(HediffDefOf.Hypothermia, false))
		{
			RestoreOriginal(p, now);
			if (s.grabWarmestOnHypothermia && p.CurJobDef != JobDefOf.Wear)
			{
				TryWearWarmest(p);
			}
			return;
		}
		float ambientTemperature = ((Thing)p).AmbientTemperature;
		bool flag = GenHostility.AnyHostileActiveThreatToPlayer(((Thing)p).Map, false, false);
		bool flag2 = original.ContainsKey(p);
		bool flag3 = lastSwitch.TryGetValue(p, out var value) && now - value < 2500;
		if (flag2 && ((ambientTemperature < s.warmThresholdC - s.hysteresisC) | flag))
		{
			RestoreOriginal(p, now);
		}
		else
		{
			if ((flag3 | flag2 | flag) || HasCombatGear(p) || ambientTemperature < s.warmThresholdC)
			{
				return;
			}
			ApparelPolicy orMakeNudist = GetOrMakeNudist();
			if (orMakeNudist == null || p.outfits.CurrentApparelPolicy == orMakeNudist)
			{
				return;
			}
			original[p] = p.outfits.CurrentApparelPolicy;
			foreach (Apparel item in p.apparel.WornApparel.ToList())
			{
				if (forcedByUs.Remove(item))
				{
					p.outfits.forcedHandler.SetForced(item, false);
				}
			}
			p.outfits.CurrentApparelPolicy = orMakeNudist;
			lastSwitch[p] = now;
			Reoptimize(p, now);
		}
	}

	private void RestoreOriginal(Pawn p, int now)
	{
		if (original.TryGetValue(p, out var value))
		{
			original.Remove(p);
			if (value != null && Current.Game.outfitDatabase.AllOutfits.Contains(value))
			{
				p.outfits.CurrentApparelPolicy = value;
			}
			lastSwitch[p] = now;
			Reoptimize(p, now);
		}
	}

	private static void Reoptimize(Pawn p, int now)
	{
		if (p.mindState != null)
		{
			p.mindState.nextApparelOptimizeTick = now;
		}
	}

	private static ApparelPolicy GetOrMakeNudist()
	{
		OutfitDatabase outfitDatabase = Current.Game.outfitDatabase;
		string name = TDMod.S.nudistPolicyName;
		ApparelPolicy val = GenCollection.FirstOrDefault<ApparelPolicy>(outfitDatabase.AllOutfits, (Predicate<ApparelPolicy>)((ApparelPolicy x) => ((Policy)x).label == name));
		if (val != null)
		{
			return val;
		}
		val = outfitDatabase.MakeNewOutfit();
		((Policy)val).label = name;
		val.filter.SetDisallowAll((IEnumerable<ThingDef>)null, (IEnumerable<SpecialThingFilterDef>)null);
		return val;
	}

	private static float Cold(Apparel a)
	{
		return StatExtension.GetStatValue((Thing)(object)a, StatDefOf.Insulation_Cold, true, -1);
	}

	private void TryWearWarmest(Pawn p)
	{
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		BodyDef body = p.RaceProps.body;
		foreach (Apparel a in (from x in ((Thing)p).Map.listerThings.ThingsInGroup((ThingRequestGroup)18).OfType<Apparel>()
			where ((Thing)x).Spawned && !ForbidUtility.IsForbidden((Thing)(object)x, p) && Cold(x) > 0f && ApparelUtility.HasPartsToWear(p, ((Thing)x).def) && EquipmentUtility.CanEquip((Thing)(object)x, p) && !FireUtility.IsBurning((Thing)(object)x)
			select x).OrderByDescending(Cold))
		{
			float num = p.apparel.WornApparel.Where((Apparel w) => !ApparelUtility.CanWearTogether(((Thing)w).def, ((Thing)a).def, body)).Sum((Func<Apparel, float>)Cold);
			if (!(Cold(a) <= num + 0.5f) && !GenCollection.Any<Apparel>(p.apparel.WornApparel, (Predicate<Apparel>)((Apparel w) => !ApparelUtility.CanWearTogether(((Thing)w).def, ((Thing)a).def, body) && p.apparel.IsLocked(w))) && ReservationUtility.CanReserveAndReach(p, new LocalTargetInfo((Thing)(object)a), (PathEndMode)3, (Danger)3, 1, -1, (ReservationLayerDef)null, false))
			{
				Job val = JobMaker.MakeJob(JobDefOf.Wear, new LocalTargetInfo((Thing)(object)a));
				val.playerForced = true;
				if (p.jobs.TryTakeOrderedJob(val, (JobTag?)JobTag.Misc, false))
				{
					forcedByUs.Add(a);
				}
				break;
			}
		}
	}

	public override void ExposeData()
	{
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Invalid comparison between Unknown and I4
		Scribe_Collections.Look<Pawn, ApparelPolicy>(ref original, "original", (LookMode)3, (LookMode)3, ref tmpP, ref tmpO, true, false, false);
		Scribe_Collections.Look<Pawn, int>(ref lastSwitch, "lastSwitch", (LookMode)3, (LookMode)1, ref tmpP2, ref tmpI, true, false, false);
		Scribe_Collections.Look<Apparel>(ref forcedByUs, "forcedByUs", (LookMode)3);
		Scribe_Collections.Look<Pawn>(ref excluded, "excluded", (LookMode)3);
		Scribe_Collections.Look<Apparel>(ref combatGear, "combatGear", (LookMode)3);
		if ((int)Scribe.mode == 4)
		{
			original = original ?? new Dictionary<Pawn, ApparelPolicy>();
			lastSwitch = lastSwitch ?? new Dictionary<Pawn, int>();
			forcedByUs = forcedByUs ?? new HashSet<Apparel>();
			combatGear = combatGear ?? new HashSet<Apparel>();
			combatGear.RemoveWhere((Apparel x) => x == null);
			excluded = excluded ?? new HashSet<Pawn>();
			excluded.RemoveWhere((Pawn x) => x == null);
			forcedByUs.RemoveWhere((Apparel x) => x == null);
			GenCollection.RemoveAll<Pawn, ApparelPolicy>(original, (Predicate<KeyValuePair<Pawn, ApparelPolicy>>)((KeyValuePair<Pawn, ApparelPolicy> kv) => kv.Key == null));
			GenCollection.RemoveAll<Pawn, int>(lastSwitch, (Predicate<KeyValuePair<Pawn, int>>)((KeyValuePair<Pawn, int> kv) => kv.Key == null));
		}
	}
}
