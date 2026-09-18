using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace LeveledReturn.Globals
{
	public sealed class LeveledGlobalProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		public int AttackId { get; private set; } = -1;

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (source is EntitySource_Parent parentSource && parentSource.Entity is Projectile parentProjectile)
			{
				AttackId = parentProjectile.GetGlobalProjectile<LeveledGlobalProjectile>().AttackId;
			}

			if (AttackId < 0)
			{
				AttackId = unchecked((int)Main.GameUpdateCount);
			}
		}
	}
}
