using Verse;

namespace ThermoDress;

public class TDSettings : ModSettings
{
	public int mode;

	public float warmThresholdC = 21f;

	public float hysteresisC = 3f;

	public string nudistPolicyName = "Nudist";

	public bool grabWarmestOnHypothermia = true;

	public bool gearUpOnThreat = true;

	public int minCombatSkill = 5;

	public override void ExposeData()
	{
		Scribe_Values.Look<int>(ref mode, "mode", 0, false);
		Scribe_Values.Look<float>(ref warmThresholdC, "warmThresholdC", 21f, false);
		Scribe_Values.Look<float>(ref hysteresisC, "hysteresisC", 3f, false);
		Scribe_Values.Look<string>(ref nudistPolicyName, "nudistPolicyName", "Nudist", false);
		Scribe_Values.Look<bool>(ref grabWarmestOnHypothermia, "grabWarmestOnHypothermia", true, false);
		Scribe_Values.Look<bool>(ref gearUpOnThreat, "gearUpOnThreat", true, false);
		Scribe_Values.Look<int>(ref minCombatSkill, "minCombatSkill", 5, false);
	}
}
