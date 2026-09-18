using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace LeveledReturn.Configs
{
	public class LeveledClientConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		[DefaultValue(-332f)]
		public float LifeBarX;

		[DefaultValue(8f)]
		public float LifeBarY;

		[DefaultValue(-332f)]
		public float ManaBarX;

		[DefaultValue(46f)]
		public float ManaBarY;

		[DefaultValue(0.5f)]
		public float ExperienceBarX;

		[DefaultValue(10f)]
		public float ExperienceBarY;
	}
}
