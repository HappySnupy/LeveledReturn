using System;
using System.Collections.Generic;
using System.IO;
using LeveledReturn.ModPlayers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace LeveledReturn.Globals
{
	public class LeveledGlobalNPC : GlobalNPC
	{
		private const int BossFirstKillExperienceMultiplier = 5;
		private const int BossRepeatKillExperiencePercent = 20;
		private const int TeamExperienceRangeTiles = 200;
		private const float TeamExperienceRangePixels = TeamExperienceRangeTiles * 16f;
		private const int NpcLevelReferenceRangeTiles = 200;
		private const float NpcLevelReferenceRangePixels = NpcLevelReferenceRangeTiles * 16f;
		private const bool UseReducedBossScaling = true;
		private const bool UseBaseStatsForExperience = true;
		private const float LifePerLevel = 0.025f;
		// Legacy boss scaling is kept for easy rollback through UseReducedBossScaling.
		private const float BossLifePerLevel = 0.01f;
		private const float DamagePerLevel = 0.015f;
		private const float BossDamagePerLevel = 0.005f;
		private const float ReducedBossLifePerLevel = 0.005f;
		private const float HardmodeLifeMultiplier = 1.5f;
		private const float HardmodeBossLifeMultiplier = 1f;
		private const float HardmodeDamageMultiplier = 1.25f;
		private const float HardmodeBossDamageMultiplier = 1f;
		private const int DefensePerLevels = 4;
		private const int MinimumLevel = 1;
		private const int MinimumLevelOffset = -3;
		private const int MaximumLevelOffset = 2;
		private const string CalamityModName = "CalamityMod";
		private const string InfernumModeModName = "InfernumMode";
		private const int ToxinDurationTicks = 300;
		private const int ToxinDamageIntervalTicks = 30;
		private const int ToxinMaxStacks = 5;
		private const float ToxinDamageRatio = 0.2f;
		private const float ToxinSpreadRatio = 0.5f;
		private const float ToxinSpreadRadius = 240f;
		private const float VenomPulseDamageMultiplier = 1.1f;

		public override bool InstancePerEntity => true;

		public int Level { get; private set; } = MinimumLevel;
		private bool levelApplied;
		private int baseLifeMax;
		private int baseDamage;
		private int baseDefense;
		private readonly Dictionary<int, List<ToxinStack>> toxinStacksByPlayer = new();
		private bool toxinNetDirty;

		private sealed class ToxinStack
		{
			public float RemainingDamage { get; set; }
			public int TicksRemaining { get; set; }

			public ToxinStack(float remainingDamage, int ticksRemaining)
			{
				RemainingDamage = remainingDamage;
				TicksRemaining = ticksRemaining;
			}
		}

		public override void OnSpawn(NPC npc, IEntitySource source)
		{
			ApplyLevel(npc);
		}

		public override void ApplyDifficultyAndPlayerScaling(NPC npc, int numPlayers, float balance, float bossAdjustment)
		{
			ApplyLevel(npc);
		}

		public override void ModifyTypeName(NPC npc, ref string typeName)
		{
			if (levelApplied)
			{
				typeName = $"Lv. {Level} {typeName}";
			}
		}

		public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
		{
			bitWriter.WriteBit(levelApplied);
			if (levelApplied)
			{
				binaryWriter.Write(Level);
			}
			binaryWriter.Write((byte)Math.Min(byte.MaxValue, toxinStacksByPlayer.Count));
			int writtenPlayers = 0;
			foreach ((int playerIndex, List<ToxinStack> stacks) in toxinStacksByPlayer)
			{
				if (writtenPlayers++ >= byte.MaxValue)
				{
					break;
				}
				binaryWriter.Write((byte)playerIndex);
				binaryWriter.Write((byte)Math.Min(byte.MaxValue, stacks.Count));
				for (int i = 0; i < stacks.Count && i < byte.MaxValue; i++)
				{
					binaryWriter.Write(stacks[i].RemainingDamage);
					binaryWriter.Write(stacks[i].TicksRemaining);
				}
			}
		}

		public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
		{
			levelApplied = bitReader.ReadBit();
			if (levelApplied)
			{
				Level = binaryReader.ReadInt32();
			}
			toxinStacksByPlayer.Clear();
			int playerCount = binaryReader.ReadByte();
			for (int i = 0; i < playerCount; i++)
			{
				int playerIndex = binaryReader.ReadByte();
				int stackCount = binaryReader.ReadByte();
				List<ToxinStack> stacks = new(stackCount);
				for (int j = 0; j < stackCount; j++)
				{
					float remainingDamage = binaryReader.ReadSingle();
					int ticksRemaining = binaryReader.ReadInt32();
					if (remainingDamage > 0f && ticksRemaining > 0)
					{
						stacks.Add(new ToxinStack(remainingDamage, ticksRemaining));
					}
				}
				if (stacks.Count > 0)
				{
					toxinStacksByPlayer[playerIndex] = stacks;
				}
			}
		}

		public override void PostAI(NPC npc)
		{
			UpdateToxin(npc);
			if (Main.netMode == NetmodeID.Server && toxinNetDirty)
			{
				npc.netUpdate = true;
				toxinNetDirty = false;
			}
		}

		public override void OnKill(NPC npc)
		{
			SpreadToxinOnDeath(npc);

			if (Main.netMode == NetmodeID.MultiplayerClient || !CanGrantExperience(npc))
			{
				return;
			}

			int playerIndex = npc.lastInteraction;
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers)
			{
				return;
			}

			Player killer = Main.player[playerIndex];
			if (!killer.active)
			{
				return;
			}

			int experience = CalculateExperience(npc);
			if (npc.boss)
			{
				GrantBossExperience(npc, killer, experience);
				return;
			}

			GrantRegularEnemyExperience(npc, killer, experience);
		}

		private static void GrantBossExperience(NPC npc, Player killer, int experience)
		{
			string bossKey = GetBossKey(npc);
			if (killer.team == 0)
			{
				GrantBossExperienceToPlayer(killer, bossKey, experience);
				return;
			}

			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player teammate = Main.player[i];
				if (!teammate.active || teammate.team != killer.team ||
					(i != killer.whoAmI && !HasBossInteraction(npc, i)))
				{
					continue;
				}

				GrantBossExperienceToPlayer(teammate, bossKey, experience);
			}
		}

		private static void GrantBossExperienceToPlayer(Player player, string bossKey, int baseExperience)
		{
			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			long experience = leveledPlayer.TryMarkBossDefeated(bossKey)
				? (long)baseExperience * BossFirstKillExperienceMultiplier
				: Math.Max(1L, ((long)baseExperience * BossRepeatKillExperiencePercent) / 100L);
			leveledPlayer.AddExperience((int)Math.Min(int.MaxValue, experience));
		}

		private static bool HasBossInteraction(NPC npc, int playerIndex)
		{
			if (npc.playerInteraction[playerIndex])
			{
				return true;
			}

			int rootIndex = npc.realLife >= 0 ? npc.realLife : npc.whoAmI;
			if (rootIndex < 0 || rootIndex >= Main.maxNPCs)
			{
				return false;
			}

			NPC root = Main.npc[rootIndex];
			if (root.playerInteraction[playerIndex])
			{
				return true;
			}

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC part = Main.npc[i];
				if ((part.whoAmI == rootIndex || part.realLife == rootIndex) &&
					part.playerInteraction[playerIndex])
				{
					return true;
				}
			}

			return false;
		}

		private static void GrantRegularEnemyExperience(NPC npc, Player killer, int experience)
		{
			if (Main.netMode == NetmodeID.SinglePlayer || killer.team == 0)
			{
				killer.GetModPlayer<LeveledPlayer>().AddExperience(experience);
				return;
			}

			float rangeSquared = TeamExperienceRangePixels * TeamExperienceRangePixels;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player teammate = Main.player[i];
				if (!teammate.active || teammate.dead || teammate.team != killer.team ||
					Vector2.DistanceSquared(teammate.Center, npc.Center) > rangeSquared)
				{
					continue;
				}

				teammate.GetModPlayer<LeveledPlayer>().AddExperience(experience);
			}
		}

		public void AddToxin(int playerIndex, int damageDone)
		{
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers || damageDone <= 0)
			{
				return;
			}

			AddToxinStack(playerIndex, damageDone * ToxinDamageRatio, ToxinDurationTicks);
		}

		public bool TryGetToxinInfo(int playerIndex, out int stacks, out int ticksRemaining)
		{
			stacks = 0;
			ticksRemaining = 0;
			if (!toxinStacksByPlayer.TryGetValue(playerIndex, out List<ToxinStack> playerStacks))
			{
				return false;
			}

			stacks = Math.Clamp(playerStacks.Count, 0, ToxinMaxStacks);
			foreach (ToxinStack stack in playerStacks)
			{
				ticksRemaining = Math.Max(ticksRemaining, stack.TicksRemaining);
			}
			return stacks > 0;
		}

		public int ConsumeToxin(int playerIndex)
		{
			if (!toxinStacksByPlayer.TryGetValue(playerIndex, out List<ToxinStack> stacks) || stacks.Count == 0)
			{
				return 0;
			}

			float remainingDamage = 0f;
			foreach (ToxinStack stack in stacks)
			{
				remainingDamage += Math.Max(0f, stack.RemainingDamage);
			}
			toxinStacksByPlayer.Remove(playerIndex);
			toxinNetDirty = true;
			return Math.Max(0, (int)Math.Round(remainingDamage * VenomPulseDamageMultiplier));
		}

		private void AddToxinStack(int playerIndex, float remainingDamage, int ticksRemaining)
		{
			if (remainingDamage <= 0f || ticksRemaining <= 0)
			{
				return;
			}

			if (!toxinStacksByPlayer.TryGetValue(playerIndex, out List<ToxinStack> stacks))
			{
				stacks = new List<ToxinStack>();
				toxinStacksByPlayer[playerIndex] = stacks;
			}

			if (stacks.Count >= ToxinMaxStacks)
			{
				int oldestIndex = 0;
				for (int i = 1; i < stacks.Count; i++)
				{
					if (stacks[i].TicksRemaining < stacks[oldestIndex].TicksRemaining)
					{
						oldestIndex = i;
					}
				}
				stacks.RemoveAt(oldestIndex);
			}
			stacks.Add(new ToxinStack(remainingDamage, ticksRemaining));
			toxinNetDirty = true;
		}

		private void UpdateToxin(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || toxinStacksByPlayer.Count == 0 || !npc.active || npc.life <= 0)
			{
				return;
			}

			foreach (int playerIndex in new List<int>(toxinStacksByPlayer.Keys))
			{
				if (playerIndex < 0 || playerIndex >= Main.maxPlayers)
				{
					toxinStacksByPlayer.Remove(playerIndex);
					continue;
				}

				Player player = Main.player[playerIndex];
				if (!player.active || player.GetModPlayer<LeveledPlayer>().SecondaryClass != LeveledSecondaryClass.Venomancer)
				{
					toxinStacksByPlayer.Remove(playerIndex);
					continue;
				}

				List<ToxinStack> stacks = toxinStacksByPlayer[playerIndex];
				int tickDamage = 0;
				for (int i = stacks.Count - 1; i >= 0; i--)
				{
					ToxinStack stack = stacks[i];
					stack.TicksRemaining--;
					if (stack.TicksRemaining % ToxinDamageIntervalTicks == 0)
					{
						int remainingDamageTicks = Math.Max(1, (stack.TicksRemaining / ToxinDamageIntervalTicks) + 1);
						int stackTickDamage = Math.Min(
							(int)Math.Ceiling(stack.RemainingDamage),
							Math.Max(0, (int)Math.Round(stack.RemainingDamage / remainingDamageTicks)));
						stack.RemainingDamage = Math.Max(0f, stack.RemainingDamage - stackTickDamage);
						tickDamage += stackTickDamage;
					}

					if (stack.TicksRemaining <= 0 || stack.RemainingDamage <= 0f)
					{
						stacks.RemoveAt(i);
					}
				}

				if (stacks.Count == 0)
				{
					toxinStacksByPlayer.Remove(playerIndex);
					toxinNetDirty = true;
				}
				if (tickDamage > 0 && npc.active && npc.life > 0)
				{
					StrikeToxinDamage(player, npc, tickDamage);
				}
				if (!npc.active || npc.life <= 0)
				{
					break;
				}
			}
		}

		private static void StrikeToxinDamage(Player player, NPC npc, int damage)
		{
			NPC.HitInfo hit = new NPC.HitInfo
			{
				Damage = Math.Max(1, damage),
				DamageType = DamageClass.Generic,
				HitDirection = 0,
				Knockback = 0f,
				Crit = false
			};
			player.StrikeNPCDirect(npc, hit);
		}

		private void SpreadToxinOnDeath(NPC npc)
		{
			if (toxinStacksByPlayer.Count == 0)
			{
				return;
			}

			NPC spreadTarget = FindNearestToxinTarget(npc);
			if (spreadTarget != null)
			{
				LeveledGlobalNPC targetGlobal = spreadTarget.GetGlobalNPC<LeveledGlobalNPC>();
				foreach ((int playerIndex, List<ToxinStack> stacks) in toxinStacksByPlayer)
				{
					foreach (ToxinStack stack in stacks)
					{
						targetGlobal.AddToxinStack(
							playerIndex,
							stack.RemainingDamage * ToxinSpreadRatio,
							stack.TicksRemaining);
					}
				}
			}

			toxinStacksByPlayer.Clear();
			toxinNetDirty = true;
		}

		private static NPC FindNearestToxinTarget(NPC source)
		{
			NPC nearest = null;
			float nearestDistanceSquared = ToxinSpreadRadius * ToxinSpreadRadius;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC candidate = Main.npc[i];
				if (!candidate.active || candidate.whoAmI == source.whoAmI || candidate.life <= 0 ||
					candidate.friendly || candidate.dontTakeDamage || !candidate.CanBeChasedBy())
				{
					continue;
				}

				float distanceSquared = Vector2.DistanceSquared(source.Center, candidate.Center);
				if (distanceSquared < nearestDistanceSquared)
				{
					nearest = candidate;
					nearestDistanceSquared = distanceSquared;
				}
			}
			return nearest;
		}

		private static bool CanGrantExperience(NPC npc)
		{
			return CanHaveLevel(npc);
		}

		private int CalculateExperience(NPC npc)
		{
			int experienceLifeMax = UseBaseStatsForExperience && levelApplied ? baseLifeMax : npc.lifeMax;
			int experienceDamage = UseBaseStatsForExperience && levelApplied ? baseDamage : npc.damage;
			int experienceDefense = UseBaseStatsForExperience && levelApplied ? baseDefense : npc.defense;
			long lifeExperience = (long)Math.Max(0, experienceLifeMax) * 3L / 20L;
			long damageExperience = Math.Max(0, experienceDamage);
			long defenseExperience = (long)Math.Max(0, experienceDefense) * 2L;
			long experience = lifeExperience + damageExperience + defenseExperience;
			return (int)Math.Clamp(experience, 1L, int.MaxValue);
		}

		private static string GetBossKey(NPC npc)
		{
			if (npc.realLife >= 0 && npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active)
			{
				npc = Main.npc[npc.realLife];
			}

			if (npc.ModNPC != null)
			{
				return npc.ModNPC.FullName;
			}

			return $"Terraria:{npc.netID}";
		}

		private void ApplyLevel(NPC npc)
		{
			if (levelApplied || Main.netMode == NetmodeID.MultiplayerClient || !CanHaveLevel(npc))
			{
				return;
			}

			Level = TryGetSharedLevel(npc, out int sharedLevel) ? sharedLevel : RollLevel(npc);
			baseLifeMax = npc.lifeMax;
			baseDamage = npc.damage;
			baseDefense = npc.defense;

			bool isBossOrBossPart = IsBossOrBossPart(npc);
			bool skipStatScaling = IsAquaticScourge(npc);
			float lifePerLevel = isBossOrBossPart ? BossLifePerLevel : LifePerLevel;
			float damagePerLevel = isBossOrBossPart ? BossDamagePerLevel : DamagePerLevel;
			float lifeMultiplier;
			float damageMultiplier;
			if (skipStatScaling)
			{
				lifeMultiplier = 1f;
				damageMultiplier = 1f;
			}
			else if (isBossOrBossPart && UseReducedBossScaling)
			{
				lifeMultiplier = 1f + (Level * ReducedBossLifePerLevel);
				damageMultiplier = 1f;
			}
			else
			{
				// Original scaling formula remains available when UseReducedBossScaling is false.
				lifeMultiplier = 1f + (Level * lifePerLevel);
				damageMultiplier = 1f + (Level * damagePerLevel);
				if (Main.hardMode)
				{
					lifeMultiplier *= isBossOrBossPart ? HardmodeBossLifeMultiplier : HardmodeLifeMultiplier;
					damageMultiplier *= isBossOrBossPart ? HardmodeBossDamageMultiplier : HardmodeDamageMultiplier;
				}
			}

			npc.lifeMax = Math.Max(1, (int)Math.Round(npc.lifeMax * lifeMultiplier));
			npc.life = npc.lifeMax;
			if (npc.damage > 0)
			{
				npc.damage = Math.Max(1, (int)Math.Round(npc.damage * damageMultiplier));
			}

			if (!isBossOrBossPart)
			{
				npc.defense += Level / DefensePerLevels;
			}

			levelApplied = true;

			if (Main.netMode == NetmodeID.Server)
			{
				NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
			}
		}

		private static bool CanHaveLevel(NPC npc)
		{
			if (npc.friendly || npc.SpawnedFromStatue)
			{
				return false;
			}

			return npc.lifeMax > 5 && (npc.damage > 0 || npc.defense > 0 || npc.boss || npc.realLife >= 0 || npc.chaseable || IsSupportedModNpc(npc));
		}

		private static bool IsBossOrBossPart(NPC npc)
		{
			if (npc.boss)
			{
				return true;
			}

			return npc.realLife >= 0 && npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active && Main.npc[npc.realLife].boss;
		}

		private static bool IsAquaticScourge(NPC npc)
		{
			return npc.ModNPC?.Mod.Name == CalamityModName &&
				npc.ModNPC.Name.StartsWith("AquaticScourge", StringComparison.Ordinal);
		}

		private static int RollLevel(NPC npc)
		{
			int playerLevel = GetReferencePlayerLevel(npc);
			return Math.Max(MinimumLevel, playerLevel + Main.rand.Next(MinimumLevelOffset, MaximumLevelOffset + 1));
		}

		private static bool TryGetSharedLevel(NPC npc, out int sharedLevel)
		{
			if (npc.realLife >= 0)
			{
				for (int i = 0; i < Main.maxNPCs; i++)
				{
					NPC other = Main.npc[i];
					if (other.active && (other.whoAmI == npc.realLife || other.realLife == npc.realLife) && other.TryGetGlobalNPC(out LeveledGlobalNPC leveledNPC) && leveledNPC.levelApplied)
					{
						sharedLevel = leveledNPC.Level;
						return true;
					}
				}
			}

			if (npc.boss || IsSupportedModNpc(npc))
			{
				string fullName = npc.ModNPC?.FullName ?? string.Empty;
				for (int i = 0; i < Main.maxNPCs; i++)
				{
					NPC other = Main.npc[i];
					if (other.active && other.type == npc.type && other.ModNPC?.FullName == fullName && other.TryGetGlobalNPC(out LeveledGlobalNPC leveledNPC) && leveledNPC.levelApplied)
					{
						sharedLevel = leveledNPC.Level;
						return true;
					}
				}
			}

			sharedLevel = MinimumLevel;
			return false;
		}

		private static bool IsSupportedModNpc(NPC npc)
		{
			string modName = npc.ModNPC?.Mod.Name ?? string.Empty;
			return modName == CalamityModName || modName == InfernumModeModName;
		}

		private static int GetReferencePlayerLevel(NPC npc)
		{
			bool useAllActivePlayers = IsBossOrBossPart(npc);
			float rangeSquared = NpcLevelReferenceRangePixels * NpcLevelReferenceRangePixels;
			int highestLevel = MinimumLevel;
			bool foundReferencePlayer = false;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (!player.active || player.dead ||
					(!useAllActivePlayers && Vector2.DistanceSquared(player.Center, npc.Center) > rangeSquared))
				{
					continue;
				}

				foundReferencePlayer = true;
				highestLevel = Math.Max(highestLevel, player.GetModPlayer<LeveledPlayer>().Level);
			}

			if (foundReferencePlayer)
			{
				return highestLevel;
			}

			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (player.active && !player.dead)
				{
					highestLevel = Math.Max(highestLevel, player.GetModPlayer<LeveledPlayer>().Level);
				}
			}

			return highestLevel;
		}
	}
}
