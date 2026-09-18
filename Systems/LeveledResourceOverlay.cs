using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.ModLoader;

namespace LeveledReturn.Systems
{
	public class LeveledResourceOverlay : ModResourceOverlay
	{
		public override bool PreDrawResourceDisplay(PlayerStatsSnapshot snapshot, IPlayerResourcesDisplaySet displaySet, bool drawingLife, ref Color textColor, out bool drawText)
		{
			drawText = false;
			return false;
		}
	}
}
