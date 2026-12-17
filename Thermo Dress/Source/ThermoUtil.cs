using RimWorld;
using Verse;

namespace ThermoDress;

public static class ThermoUtil
{
	private static readonly string[] nudeDefs = new string[2] { "Nudity_Male_Mandatory", "Nudity_Female_Mandatory" };

	private static TDSettings S => TDMod.S;

	public static bool FaithNude(Pawn p)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Invalid comparison between Unknown and I4
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Invalid comparison between Unknown and I4
		Ideo val = ((p != null) ? p.Ideo : null);
		if (val == null)
		{
			return false;
		}
		foreach (Precept item in val.PreceptsListForReading)
		{
			string defName = ((Def)item.def).defName;
			if (defName == "Nudity_Male_Mandatory" && (int)p.gender == 1)
			{
				return true;
			}
			if (defName == "Nudity_Female_Mandatory" && (int)p.gender == 2)
			{
				return true;
			}
		}
		return false;
	}

	public static bool Applies(Pawn p)
	{
		if (S.mode == 2)
		{
			return false;
		}
		if (S.mode == 1)
		{
			return true;
		}
		return FaithNude(p);
	}
}
