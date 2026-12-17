using RimWorld;
using UnityEngine;
using Verse;

namespace ThermoDress;

[StaticConstructorOnStartup]
public static class ThermoTex
{
	public static readonly Texture2D Button = ContentFinder<Texture2D>.Get("UI/ThermoDress", false) ?? TexCommand.ForbidOff;
}
