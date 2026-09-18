using LeveledReturn.ModPlayers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Items
{
	public class ExperienceFruit : ModItem
	{
		private const int ExperiencePercent = 5;

		public override string Texture => $"Terraria/Images/Item_{ItemID.LifeFruit}";

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.UseSound = SoundID.Item4;
			Item.rare = ItemRarityID.Lime;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override bool? UseItem(Player player)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				player.GetModPlayer<LeveledPlayer>().AddRequiredExperiencePercent(ExperiencePercent);
			}

			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.LifeFruit, 20)
				.Register();
		}
	}
}
