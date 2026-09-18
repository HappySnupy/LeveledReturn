using System;
using LeveledReturn.Globals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Projectiles
{
	public sealed class VenomPulseProjectile : ModProjectile
	{
		private const float ExpansionPerTick = 16f;
		private const float MaximumRadius = 480f;
		private readonly bool[] hitTargets = new bool[Main.maxNPCs];

		public override string Texture => "Terraria/Images/Projectile_0";

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = (int)Math.Ceiling(MaximumRadius / ExpansionPerTick) + 1;
			Projectile.hide = true;
		}

		public override void AI()
		{
			float previousRadius = Projectile.ai[0];
			float radius = Math.Min(MaximumRadius, previousRadius + ExpansionPerTick);
			Projectile.ai[0] = radius;

			HitToxinTargets(previousRadius, radius);
			SpawnPulseDust(radius);
			if (radius >= MaximumRadius)
			{
				Projectile.Kill();
			}
		}

		private void HitToxinTargets(float previousRadius, float radius)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient ||
				Projectile.owner < 0 || Projectile.owner >= Main.maxPlayers)
			{
				return;
			}

			Player owner = Main.player[Projectile.owner];
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				if (hitTargets[i])
				{
					continue;
				}

				NPC npc = Main.npc[i];
				if (!npc.active || npc.life <= 0 || npc.friendly || npc.dontTakeDamage || !npc.CanBeChasedBy())
				{
					continue;
				}

				float distance = Vector2.Distance(Projectile.Center, npc.Center);
				float targetRadius = Math.Max(npc.width, npc.height) * 0.5f;
				if (distance + targetRadius < previousRadius || distance - targetRadius > radius)
				{
					continue;
				}

				hitTargets[i] = true;
				int pulseDamage = npc.GetGlobalNPC<LeveledGlobalNPC>().ConsumeToxin(Projectile.owner);
				if (pulseDamage <= 0)
				{
					continue;
				}

				NPC.HitInfo hit = new NPC.HitInfo
				{
					Damage = pulseDamage,
					DamageType = DamageClass.Generic,
					HitDirection = npc.Center.X < Projectile.Center.X ? -1 : 1,
					Knockback = 0f,
					Crit = false
				};
				owner.StrikeNPCDirect(npc, hit);
			}
		}

		private void SpawnPulseDust(float radius)
		{
			if (Main.dedServ)
			{
				return;
			}

			int dustCount = Math.Max(8, (int)(radius / 24f));
			float rotationOffset = Main.GameUpdateCount * 0.04f;
			for (int i = 0; i < dustCount; i++)
			{
				float angle = MathHelper.TwoPi * i / dustCount + rotationOffset;
				Vector2 direction = angle.ToRotationVector2();
				Dust dust = Dust.NewDustPerfect(
					Projectile.Center + (direction * radius),
					DustID.Venom,
					direction * 0.6f,
					100,
					new Color(126, 255, 72),
					1.15f);
				dust.noGravity = true;
			}
		}
	}
}
