using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LeveledReturn.Globals
{
	public class LeveledGlobalItem : GlobalItem
	{
		public override bool CanUseItem(Item item, Player player)
		{
			return item.type != ItemID.LifeforcePotion;
		}

		public override bool CanPickup(Item item, Player player)
		{
			return item.type != ItemID.LifeforcePotion;
		}

		public override void PostUpdate(Item item)
		{
			if (item.type == ItemID.LifeforcePotion)
			{
				item.TurnToAir();
			}
		}

		public override void UpdateInventory(Item item, Player player)
		{
			if (item.type == ItemID.LifeforcePotion)
			{
				item.TurnToAir();
			}
		}

		public override bool CanResearch(Item item)
		{
			return item.type != ItemID.LifeforcePotion;
		}

		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (item.type != ItemID.LifeforcePotion)
			{
				return;
			}

			tooltips.Add(new TooltipLine(Mod, "LeveledReturnDisabled", Language.GetTextValue("Mods.LeveledReturn.UI.Messages.DisabledItem"))
			{
				OverrideColor = Color.IndianRed
			});
		}
	}
}
