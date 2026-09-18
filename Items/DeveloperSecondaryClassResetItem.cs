using LeveledReturn.ModPlayers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Items
{
	public class DeveloperSecondaryClassResetItem : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.CrystalShard}";

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 24;
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.UseSound = SoundID.Item4;
			Item.rare = ItemRarityID.Red;
			Item.value = 0;
		}

		public override bool? UseItem(Player player)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				player.GetModPlayer<LeveledPlayer>().ResetSecondaryClass();
			}

			return true;
		}
	}
}
