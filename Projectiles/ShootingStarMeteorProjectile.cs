using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Projectiles
{
	public sealed class ShootingStarMeteorProjectile : ModProjectile
	{
		private const float HomingRange = 480f;
		private const float HomingStrength = 0.06f;

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.Starfury}";

		public override void SetDefaults()
		{
			Projectile.CloneDefaults(ProjectileID.Starfury);
			AIType = ProjectileID.Starfury;
			Projectile.DamageType = DamageClass.Generic;
			Projectile.penetrate = 1;
			Projectile.tileCollide = false;
			Projectile.timeLeft = 120;
		}

		public override void AI()
		{
			Projectile.tileCollide = false;
			NPC target = FindHomingTarget();
			if (target == null)
			{
				return;
			}

			float speed = Projectile.velocity.Length();
			if (speed <= 0f)
			{
				return;
			}

			Vector2 desiredVelocity = Projectile.DirectionTo(target.Center) * speed;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, desiredVelocity, HomingStrength);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.DisableCrit();
		}

		private NPC FindHomingTarget()
		{
			NPC nearestTarget = null;
			float nearestDistanceSquared = HomingRange * HomingRange;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC candidate = Main.npc[i];
				if (!candidate.CanBeChasedBy(Projectile))
				{
					continue;
				}

				float distanceSquared = Vector2.DistanceSquared(Projectile.Center, candidate.Center);
				if (distanceSquared < nearestDistanceSquared)
				{
					nearestDistanceSquared = distanceSquared;
					nearestTarget = candidate;
				}
			}
			return nearestTarget;
		}
	}
}
