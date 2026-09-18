using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn.Globals
{
	public class LeveledGlobalBossBar : GlobalBossBar
	{
		private const string CalamityModName = "CalamityMod";
		private const string InfernumModeModName = "InfernumMode";

		public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
		{
			if (TryGetSharedBossLife(npc, out int life, out int lifeMax))
			{
				drawParams.Life = life;
				drawParams.LifeMax = lifeMax;
			}

			return true;
		}

		private static bool TryGetSharedBossLife(NPC npc, out int life, out int lifeMax)
		{
			if (IsMoonLordPart(npc))
			{
				return TryGetMoonLordLife(out life, out lifeMax);
			}

			if (npc.realLife >= 0)
			{
				return TryGetRealLifeGroupLife(npc.realLife, out life, out lifeMax);
			}

			if (npc.boss && IsSupportedModNpc(npc))
			{
				return TryGetSupportedModBossLife(npc, out life, out lifeMax);
			}

			life = 0;
			lifeMax = 0;
			return false;
		}

		private static bool TryGetMoonLordLife(out int life, out int lifeMax)
		{
			life = 0;
			lifeMax = 0;
			long totalLife = 0;
			long totalLifeMax = 0;
			int parts = 0;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc.active && IsMoonLordPart(npc))
				{
					totalLife += npc.life;
					totalLifeMax += npc.lifeMax;
					parts++;
				}
			}

			life = (int)System.Math.Clamp(totalLife, 0L, int.MaxValue);
			lifeMax = (int)System.Math.Clamp(totalLifeMax, 0L, int.MaxValue);
			return parts > 1 && lifeMax > 0;
		}

		private static bool TryGetRealLifeGroupLife(int realLife, out int life, out int lifeMax)
		{
			life = 0;
			lifeMax = 0;
			long totalLife = 0;
			long totalLifeMax = 0;
			int parts = 0;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc.active && (npc.whoAmI == realLife || npc.realLife == realLife))
				{
					totalLife += npc.life;
					totalLifeMax += npc.lifeMax;
					parts++;
				}
			}

			life = (int)System.Math.Clamp(totalLife, 0L, int.MaxValue);
			lifeMax = (int)System.Math.Clamp(totalLifeMax, 0L, int.MaxValue);
			return parts > 1 && lifeMax > 0;
		}

		private static bool TryGetSupportedModBossLife(NPC source, out int life, out int lifeMax)
		{
			life = 0;
			lifeMax = 0;
			long totalLife = 0;
			long totalLifeMax = 0;
			int parts = 0;
			string modName = source.ModNPC?.Mod.Name ?? string.Empty;
			bool sourceHasBossBar = BossBarLoader.NpcToBossBar(source, out ModBossBar sourceBossBar);

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || !npc.boss || npc.friendly || npc.ModNPC?.Mod.Name != modName)
				{
					continue;
				}

				bool sharesBossBar = sourceHasBossBar &&
					BossBarLoader.NpcToBossBar(npc, out ModBossBar npcBossBar) &&
					npcBossBar == sourceBossBar;
				if (npc.type == source.type || sharesBossBar)
				{
					totalLife += npc.life;
					totalLifeMax += npc.lifeMax;
					parts++;
				}
			}

			life = (int)System.Math.Clamp(totalLife, 0L, int.MaxValue);
			lifeMax = (int)System.Math.Clamp(totalLifeMax, 0L, int.MaxValue);
			return parts > 1 && lifeMax > 0;
		}

		private static bool IsMoonLordPart(NPC npc)
		{
			return npc.type == NPCID.MoonLordCore || npc.type == NPCID.MoonLordHead || npc.type == NPCID.MoonLordHand;
		}

		private static bool IsSupportedModNpc(NPC npc)
		{
			string modName = npc.ModNPC?.Mod.Name ?? string.Empty;
			return modName == CalamityModName || modName == InfernumModeModName;
		}
	}
}
