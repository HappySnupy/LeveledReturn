using LeveledReturn.ModPlayers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Items
{
	public class DeveloperLevelUpItem : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.FallenStar}";

		public override void SetDefaults()
		{
			Item.width = 22;
			Item.height = 22;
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
				player.GetModPlayer<LeveledPlayer>().AddLevels(1);
			}

			return true;
		}
	}
}
