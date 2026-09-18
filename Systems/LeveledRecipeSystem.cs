using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Systems
{
	public class LeveledRecipeSystem : ModSystem
	{
		public override void PostAddRecipes()
		{
			for (int i = 0; i < Recipe.numRecipes; i++)
			{
				Recipe recipe = Main.recipe[i];
				if (recipe.createItem.type == ItemID.LifeforcePotion)
				{
					recipe.DisableRecipe();
				}
			}
		}
	}
}
