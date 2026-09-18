using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using LeveledReturn.Globals;
using LeveledReturn.Projectiles;
using LeveledReturn.Skills;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace LeveledReturn.ModPlayers
{
	internal enum LeveledHitKind : byte
	{
		Other,
		Melee,
		TrueMelee,
		Magic,
		Ranged,
		Summon,
		Rogue
	}

	public enum LeveledPrimaryClass
	{
		None,
		Warrior,
		Sorcerer,
		Ranger,
		Summoner,
		Rogue
	}

	public enum LeveledSecondaryClass
	{
		None,
		Guardian,
		Berserker,
		Archmage,
		BloodMage,
		ShootingStar,
		Marksman,
		SwarmLord,
		Punisher,
		Wraith,
		Venomancer
	}

	public class LeveledPlayer : ModPlayer
	{
		public const int MaximumEquippedPassiveSkills = 3;
		public const int BaseMaxLife = 100;
		public const int StatPointsPerLevel = 3;
		public const int MilestoneSize = 5;
		public const float VitalityLifePercentPerMilestone = 0.05f;
		public const float PowerDamagePercentPerPoint = 0.01f;
		public const float PowerDamagePercentPerMilestone = 0.03f;
		public const int GuardDefensePerMilestone = 5;
		public const float FocusCritChancePerPoint = 0.5f;
		public const float FocusManaPercentPerMilestone = 0.03f;
		public const float FocusCritDamagePercentPerMilestone = 0.02f;
		public const float AgilitySpeedPercentPerPoint = 0.005f;
		public const float AgilitySpeedPercentPerMilestone = 0.02f;
		public const int PrimaryClassRequiredLevel = 30;
		public const int SecondaryClassRequiredLevel = 60;
		public const float GuardianMaxLifeBonus = 0.5f;
		public const float GuardianDefenseBonus = 0.25f;
		public const float GuardianDamageMultiplier = 0.75f;
		public const float GuardianShieldDefenseMultiplier = 5f;
		public const int GuardianShieldDurationTicks = 1800;
		public const int GuardianShieldCooldownTicks = 2700;
		public const float GuardianShieldIncomingDamageMultiplier = 0.8f;
		public const int GuardianShieldLifeRegenDefenseDivisor = 6;
		public const float BerserkerMaxLifeBonus = 0.25f;
		public const float BerserkerDamageBonus = 0.15f;
		public const float BerserkerAttackSpeedBonus = 0.15f;
		public const float BerserkerIncomingDamageMultiplier = 1.2f;
		public const int BerserkerBloodRageMax = 100;
		public const int BerserkerBloodRageGain = 5;
		public const int BerserkerBloodRageBossGain = 8;
		public const int BerserkerBloodRageDecayDelayTicks = 300;
		public const int BerserkerBloodRageInternalCooldownTicks = 15;
		public const float BerserkerBloodRageDecayPerTick = 0.5f;
		public const float BerserkerBloodRageMaxDamageBonus = 0.25f;
		public const float BerserkerBloodRageMaxAttackSpeedBonus = 0.2f;
		public const float BerserkerBloodRageMaxMoveSpeedBonus = 0.5f;
		public const float BerserkerCloseQuartersMaxDamageBonus = 0.15f;
		public const float BerserkerCloseQuartersFullBonusDistance = 120f;
		public const float BerserkerCloseQuartersMaxDistance = 300f;
		public const float BerserkerBaseLifeStealRatio = 0.01f;
		public const float BerserkerBloodRageMaxLifeStealBonus = 0.02f;
		public const int BerserkerBloodPactDurationTicks = 600;
		public const int BerserkerBloodPactCooldownTicks = 1800;
		public const float BerserkerBloodPactMaxSacrificeRatio = 0.5f;
		public const float BerserkerBloodPactMaxDamageBonus = 0.25f;
		public const float BerserkerBloodPactMaxAttackSpeedBonus = 0.2f;
		public const float BerserkerBloodPactMaxLifeStealBonus = 0.05f;
		public const float ArchmageMaxManaBonus = 0.2f;
		public const int ArchmageManaPerDamagePercent = 25;
		public const float ArchmageMaxLifeMultiplier = 0.5f;
		public const int ArchmageShieldRechargeCooldownTicks = 1800;
		public const float BloodMageMagicDamageMultiplier = 0.9f;
		public const float BloodMageIncomingDamageMultiplier = 1.5f;
		public const float BloodMageLifeCostMultiplier = 1.2f;
		public const float BloodMageManaRegenConversion = 0.03f;
		public const float BloodMageLifeStealRatio = 0.015f;
		public const int BloodMageLifeStealDurationTicks = 180;
		public const int BloodStasisDurationTicks = 180;
		public const int BloodStasisCooldownTicks = 3600;
		public const float ShootingStarDamageMultiplier = 0.9f;
		public const float ShootingStarAttackSpeedBonus = 0.3f;
		public const float ShootingStarMoveSpeedBonus = 0.1f;
		public const float ShootingStarMaxExcessCritAttackSpeedBonus = 0.15f;
		public const int ShootingStarMeteorHitsRequired = 5;
		public const int ShootingStarMeteorHitExpireTicks = 900;
		public const float ShootingStarMeteorDamageRatio = 0.3f;
		public const int ShootingStarDashCooldownTicks = 600;
		public const int ShootingStarDashCooldownReductionTicks = 60;
		public const int ShootingStarDashCooldownReductionDelayTicks = 60;
		public const float ShootingStarDashSpeed = 12f;
		public const float MarksmanCritChanceBonus = 10f;
		public const float MarksmanCritDamageBonus = 0.2f;
		public const float MarksmanDistanceMaxDamageBonus = 0.15f;
		public const float MarksmanDistanceBonusStart = 400f;
		public const float MarksmanDistanceBonusEnd = 900f;
		public const int MarksmanMarkDurationTicks = 600;
		public const int MarksmanMarkMaxStacks = 5;
		public const float MarksmanMarkDetonationDamageRatio = 0.2f;
		public const int MarksmanEvadeDurationTicks = 120;
		public const int MarksmanEvadeCooldownTicks = 1800;
		public const int MarksmanEvadeBuffDurationTicks = 300;
		public const float MarksmanEvadeDamageBonus = 0.1f;
		public const int SwarmLordMinionSlotBonus = 2;
		public const float SwarmLordSummonDamagePenalty = 0.15f;
		public const float SwarmLordDamagePerUsedSlot = 0.02f;
		public const float SwarmLordMaxSlotDamageBonus = 0.24f;
		public const float SwarmLordMoveSpeedBonus = 0.1f;
		public const int HiveMindDurationTicks = 480;
		public const int HiveMindCooldownTicks = 1800;
		public const float HiveMindSummonDamageBonus = 0.2f;
		public const float HiveMindSplashDamageRatio = 0.2f;
		public const float HiveMindSplashRadius = 160f;
		public const float PunisherSummonDamageBonus = 0.1f;
		public const float PunisherWhipDamageBonus = 0.15f;
		public const float PunisherWhipAttackSpeedBonus = 0.2f;
		public const float PunisherWhipRangeBonus = 0.15f;
		public const int PunisherCommandMarkDurationTicks = 360;
		public const float PunisherCommandMarkDamageBonus = 0.15f;
		public const int PunishmentDurationTicks = 360;
		public const int PunishmentCooldownTicks = 1500;
		public const float PunishmentDamageBonus = 0.2f;
		public const float PunishmentCritChance = 15f;
		public const float PunishmentTargetSearchRadius = 240f;
		public const float WraithMaxLifeMultiplier = 0.7f;
		public const float WraithMoveSpeedBonus = 0.2f;
		public const float WraithProjectileSpeedMultiplier = 1.15f;
		public const float WraithMaxManaBonus = 0.1f;
		public const int ManaInfusionMaxCharges = 5;
		public const int ManaInfusionDurationTicks = 900;
		public const int ManaInfusionCooldownTicks = 2700;
		public const float ManaInfusionCurrentManaCostRatio = 0.2f;
		public const float ManaInfusionDamageBonusPerMana = 0.001f;
		public const float ManaInfusionMaxLifeStealRatio = 0.1f;
		public const float VenomancerDirectDamageMultiplier = 0.8f;
		public const float VenomancerStealthRegenMultiplier = 1.15f;
		public const int VenomancerToxinApplyCooldownTicks = 15;
		public const int VenomPulseCooldownTicks = 1800;
		public const float WarriorMaxLifePercentBonus = 0.2f;
		public const float SorcererMaxManaPercentBonus = 0.2f;
		public const int SorcererMissingManaPerDamagePercent = 20;
		public const float SorcererMaxMissingManaDamageBonus = 0.1f;
		public const float RangerDamageBonus = 0.1f;
		public const float RangerMoveSpeedBonus = 0.05f;
		public const float RangerAttackSpeedBonus = 0.05f;
		public const int SummonerMinionSlotBonus = 1;
		public const float SummonerMoveSpeedBonus = 0.1f;
		private const string CalamityModName = "CalamityMod";
		private const string CalamityRogueDamageClassName = "RogueDamageClass";
		private const int MaximumSyncedCollectionEntries = 4096;
		private const int MaximumSkillIdLength = 128;
		private const int MaximumReportedHitEffectsPerTick = 256;
		private static FieldInfo calamityStealthGenStandstillField;
		private static FieldInfo calamityStealthGenMovingField;
		public const float RogueCritDamageBonus = 0.2f;
		public const int WarriorLifeStealCooldownTicks = 600;
		public const float WarriorLifeStealDamageRatio = 0.1f;
		public const float WarriorLifeStealMaxLifeRatio = 0.1f;

		public int Level { get; private set; }
		public int Experience { get; private set; }
		public int StatPoints { get; private set; }
		public int Vitality { get; private set; }
		public int Power { get; private set; }
		public int Guard { get; private set; }
		public int Focus { get; private set; }
		public int Agility { get; private set; }
		public LeveledPrimaryClass PrimaryClass { get; private set; }
		public LeveledSecondaryClass SecondaryClass { get; private set; }
		private readonly HashSet<string> defeatedBosses = new HashSet<string>();
		private readonly HashSet<string> unlockedSkills = new HashSet<string>();
		private readonly List<string> equippedPassiveSkills = new List<string>();
		private string equippedActiveSkill = string.Empty;
		private int warriorLifeStealCooldown;
		private int guardianShield;
		private int guardianShieldCooldown;
		private int guardianShieldTicks;
		private float berserkerBloodRage;
		private int berserkerBloodRageDecayDelay;
		private int berserkerBloodRageInternalCooldown;
		private int berserkerBloodPactCooldown;
		private int berserkerBloodPactTicks;
		private float berserkerBloodPactPower;
		private int shootingStarMeteorHits;
		private int shootingStarMeteorHitExpireTimer;
		private int shootingStarHitCountDelay;
		private int shootingStarDashCooldown;
		private int shootingStarDashCooldownReductionDelay;
		private int marksmanEvadeCooldown;
		private int marksmanEvadeTicks;
		private int marksmanEvadeBuffTicks;
		private readonly Dictionary<int, MarksmanMarkEntry> marksmanMarks = new Dictionary<int, MarksmanMarkEntry>();
		private int hiveMindCooldown;
		private int hiveMindTicks;
		private readonly Dictionary<int, int> punisherCommandMarks = new Dictionary<int, int>();
		private int punisherLastMarkedTarget = -1;
		private int punishmentTarget = -1;
		private int punishmentCooldown;
		private int punishmentTicks;
		private int manaShield;
		private int manaShieldRechargeCooldown;
		private int bloodMageManaCapacity;
		private readonly List<BloodHealingEntry> bloodHealingEntries = new List<BloodHealingEntry>();
		private float pendingBloodHealingThisTick;
		private int bloodStasisCooldown;
		private int bloodStasisTicks;
		private int manaInfusionCharges;
		private int manaInfusionTicks;
		private int manaInfusionCooldown;
		private readonly Dictionary<int, float> pendingManaInfusionLifeStealByTarget = new();
		private int lastManaInfusionAttackId = -1;
		private int venomancerToxinApplyCooldown;
		private int venomPulseCooldown;
		private bool progressionNetDirty;
		private bool initialProgressionReceived;
		private bool combatNetDirty;
		private bool initialCombatStateReceived;
		private int reportedHitEffectsThisTick;
		private bool combatNetBroadcastDirty;

		private sealed class BloodHealingEntry
		{
			public float HealingPerTick { get; }
			public int TicksRemaining { get; set; }

			public BloodHealingEntry(float totalHealing)
			{
				HealingPerTick = totalHealing / BloodMageLifeStealDurationTicks;
				TicksRemaining = BloodMageLifeStealDurationTicks;
			}
		}

		private sealed class MarksmanMarkEntry
		{
			public int Stacks { get; set; }
			public int TicksRemaining { get; set; }
			public int AccumulatedDamage { get; set; }
		}
		public bool CanAdvancePrimaryClass => Level >= PrimaryClassRequiredLevel && PrimaryClass == LeveledPrimaryClass.None;
		public bool CanAdvanceSecondaryClass => Level >= SecondaryClassRequiredLevel && PrimaryClass != LeveledPrimaryClass.None && SecondaryClass == LeveledSecondaryClass.None;
		public IReadOnlyCollection<string> UnlockedSkills => unlockedSkills;
		public IReadOnlyList<string> EquippedPassiveSkills => equippedPassiveSkills;
		public string EquippedActiveSkill => equippedActiveSkill;
		public int WarriorLifeStealCooldown => warriorLifeStealCooldown;
		public int GuardianShield => guardianShield;
		public int GuardianShieldCooldown => guardianShieldCooldown;
		public int GuardianShieldTicks => guardianShieldTicks;
		public int MaxGuardianShield => SecondaryClass == LeveledSecondaryClass.Guardian ? Math.Max(1, (int)Math.Round(Player.statDefense * (double)GuardianShieldDefenseMultiplier)) : 0;
		public int BerserkerBloodRage => (int)Math.Round(berserkerBloodRage);
		public int BerserkerBloodRageDecayDelay => berserkerBloodRageDecayDelay;
		public int BerserkerBloodPactCooldown => berserkerBloodPactCooldown;
		public int BerserkerBloodPactTicks => berserkerBloodPactTicks;
		public float BerserkerBloodPactPower => SecondaryClass == LeveledSecondaryClass.Berserker ? berserkerBloodPactPower : 0f;
		public int ShootingStarMeteorHits => SecondaryClass == LeveledSecondaryClass.ShootingStar ? shootingStarMeteorHits : 0;
		public int ShootingStarDashCooldown => shootingStarDashCooldown;
		public int MarksmanEvadeCooldown => marksmanEvadeCooldown;
		public int MarksmanEvadeTicks => marksmanEvadeTicks;
		public int MarksmanEvadeBuffTicks => marksmanEvadeBuffTicks;
		public int HiveMindCooldown => hiveMindCooldown;
		public int HiveMindTicks => hiveMindTicks;
		public int PunishmentCooldown => punishmentCooldown;
		public int PunishmentTicks => punishmentTicks;
		public int ManaInfusionCharges => manaInfusionCharges;
		public int ManaInfusionTicks => manaInfusionTicks;
		public int ManaInfusionCooldown => manaInfusionCooldown;
		public int VenomPulseCooldown => venomPulseCooldown;
		public bool TryGetMarksmanMark(int npcIndex, out int stacks, out int ticksRemaining)
		{
			stacks = 0;
			ticksRemaining = 0;
			if (SecondaryClass != LeveledSecondaryClass.Marksman || !marksmanMarks.TryGetValue(npcIndex, out MarksmanMarkEntry entry))
			{
				return false;
			}

			stacks = Math.Clamp(entry.Stacks, 0, MarksmanMarkMaxStacks);
			ticksRemaining = Math.Max(0, entry.TicksRemaining);
			return stacks > 0;
		}
		public int ManaShield => manaShield;
		public int MaxManaShield => SecondaryClass == LeveledSecondaryClass.Archmage ? Math.Max(0, Player.statManaMax2) : 0;
		public int ManaShieldRechargeCooldown => manaShieldRechargeCooldown;
		public int BloodMageManaCapacity => bloodMageManaCapacity;
		public int BloodStasisCooldown => bloodStasisCooldown;
		public int BloodStasisTicks => bloodStasisTicks;
		public bool IsBloodStasisActive => SecondaryClass == LeveledSecondaryClass.BloodMage && bloodStasisTicks > 0;
		public bool TryGetActiveSkillCooldown(string skillId, out int remainingTicks, out int totalTicks)
		{
			remainingTicks = 0;
			totalTicks = 0;
			switch (skillId)
			{
				case "guardian.shield":
					remainingTicks = guardianShieldCooldown;
					totalTicks = GuardianShieldCooldownTicks;
					break;
				case "berserker.blood_pact":
					remainingTicks = berserkerBloodPactCooldown;
					totalTicks = BerserkerBloodPactCooldownTicks;
					break;
				case "archmage.recharge":
					remainingTicks = manaShieldRechargeCooldown;
					totalTicks = ArchmageShieldRechargeCooldownTicks;
					break;
				case "blood_mage.stasis":
					remainingTicks = bloodStasisCooldown;
					totalTicks = BloodStasisCooldownTicks;
					break;
				case "shooting_star.dash":
					remainingTicks = shootingStarDashCooldown;
					totalTicks = ShootingStarDashCooldownTicks;
					break;
				case "marksman.evade":
					remainingTicks = marksmanEvadeCooldown;
					totalTicks = MarksmanEvadeCooldownTicks;
					break;
				case "swarm_lord.hive_mind":
					remainingTicks = hiveMindCooldown;
					totalTicks = HiveMindCooldownTicks;
					break;
				case "punisher.punishment":
					remainingTicks = punishmentCooldown;
					totalTicks = PunishmentCooldownTicks;
					break;
				case "wraith.mana_infusion":
					remainingTicks = manaInfusionCooldown;
					totalTicks = ManaInfusionCooldownTicks;
					break;
				case "venomancer.venom_pulse":
					remainingTicks = venomPulseCooldown;
					totalTicks = VenomPulseCooldownTicks;
					break;
			}

			return remainingTicks > 0 && totalTicks > 0;
		}
		public float PendingBloodHealing
		{
			get
			{
				float total = pendingBloodHealingThisTick;
				foreach (BloodHealingEntry entry in bloodHealingEntries)
				{
					total += entry.HealingPerTick * entry.TicksRemaining;
				}
				return total;
			}
		}
		public int RequiredExp => GetRequiredExperience(Level);
		public int MaxLife
		{
			get
			{
				int flatLife = GetVanillaPermanentMaxLife() + GetVitalityFlatLifeBonus(Vitality);
				float lifeMultiplier = 1f + GetLeveledMaxLifePercentBonus();
				float secondaryMultiplier = SecondaryClass switch
				{
					LeveledSecondaryClass.Archmage => ArchmageMaxLifeMultiplier,
					LeveledSecondaryClass.Wraith => WraithMaxLifeMultiplier,
					_ => 1f
				};
				int maxLife = (int)Math.Round(flatLife * lifeMultiplier * secondaryMultiplier);
				if (SecondaryClass == LeveledSecondaryClass.BloodMage)
				{
					maxLife += bloodMageManaCapacity;
				}
				return Math.Max(1, maxLife);
			}
		}

		public override void Initialize()
		{
			Level = 1;
			Experience = 0;
			StatPoints = 0;
			Vitality = 0;
			Power = 0;
			Guard = 0;
			Focus = 0;
			Agility = 0;
			PrimaryClass = LeveledPrimaryClass.None;
			SecondaryClass = LeveledSecondaryClass.None;
			unlockedSkills.Clear();
			equippedPassiveSkills.Clear();
			equippedActiveSkill = string.Empty;
			warriorLifeStealCooldown = 0;
			guardianShield = 0;
			guardianShieldCooldown = 0;
			guardianShieldTicks = 0;
			berserkerBloodRage = 0f;
			berserkerBloodRageDecayDelay = 0;
			berserkerBloodRageInternalCooldown = 0;
			berserkerBloodPactCooldown = 0;
			berserkerBloodPactTicks = 0;
			berserkerBloodPactPower = 0f;
			shootingStarMeteorHits = 0;
			shootingStarMeteorHitExpireTimer = 0;
			shootingStarHitCountDelay = 0;
			shootingStarDashCooldown = 0;
			shootingStarDashCooldownReductionDelay = 0;
			marksmanEvadeCooldown = 0;
			marksmanEvadeTicks = 0;
			marksmanEvadeBuffTicks = 0;
			marksmanMarks.Clear();
			hiveMindCooldown = 0;
			hiveMindTicks = 0;
			punisherCommandMarks.Clear();
			punisherLastMarkedTarget = -1;
			punishmentTarget = -1;
			punishmentCooldown = 0;
			punishmentTicks = 0;
			manaShield = 0;
			manaShieldRechargeCooldown = 0;
			bloodMageManaCapacity = 0;
			bloodHealingEntries.Clear();
			pendingBloodHealingThisTick = 0f;
			bloodStasisCooldown = 0;
			bloodStasisTicks = 0;
			manaInfusionCharges = 0;
			manaInfusionTicks = 0;
			manaInfusionCooldown = 0;
			pendingManaInfusionLifeStealByTarget.Clear();
			lastManaInfusionAttackId = -1;
			venomancerToxinApplyCooldown = 0;
			venomPulseCooldown = 0;
			defeatedBosses.Clear();
			progressionNetDirty = false;
			initialProgressionReceived = false;
			combatNetDirty = false;
			initialCombatStateReceived = false;
			reportedHitEffectsThisTick = 0;
			pendingManaInfusionLifeStealByTarget.Clear();
			combatNetBroadcastDirty = false;
			ClampLifeToMax();
		}

		public override void ResetEffects()
		{
			ApplyStats();
			ApplyEquippedPassiveSkills();
		}

		public override void PreUpdate()
		{
			if (!IsBloodStasisActive)
			{
				return;
			}

			Player.noItems = true;
			Player.channel = false;
			Player.itemAnimation = 0;
			Player.itemTime = 0;
		}

		public override void SetControls()
		{
			if (!IsBloodStasisActive)
			{
				return;
			}

			Player.controlUp = false;
			Player.controlDown = false;
			Player.controlLeft = false;
			Player.controlRight = false;
			Player.controlJump = false;
			Player.controlUseItem = false;
			Player.controlUseTile = false;
			Player.controlHook = false;
			Player.controlMount = false;
			Player.controlQuickHeal = false;
			Player.controlQuickMana = false;
			Player.controlThrow = false;
		}

		public override void PreUpdateMovement()
		{
			if (IsBloodStasisActive)
			{
				Player.velocity = Vector2.Zero;
			}
		}

		public override void ModifyMaxStats(out StatModifier health, out StatModifier mana)
		{
			base.ModifyMaxStats(out health, out mana);
			health.Base += GetVitalityFlatLifeBonus(Vitality);
			health += GetLeveledMaxLifePercentBonus();
			if (SecondaryClass == LeveledSecondaryClass.Archmage)
			{
				health *= ArchmageMaxLifeMultiplier;
			}
			else if (SecondaryClass == LeveledSecondaryClass.Wraith)
			{
				health *= WraithMaxLifeMultiplier;
			}
		}

		public override void PostUpdate()
		{
			if (warriorLifeStealCooldown > 0)
			{
				warriorLifeStealCooldown--;
			}
			UpdateGuardianShield();
			UpdateBerserkerBloodRage();
			UpdateBerserkerBloodPact();
			UpdateShootingStarEffects();
			UpdateMarksmanEffects();
			UpdateSwarmLordEffects();
			UpdatePunisherEffects();
			UpdateWraithEffects();
			UpdateVenomancerEffects();
			UpdateBloodStasis();
			if (manaShieldRechargeCooldown > 0)
			{
				manaShieldRechargeCooldown--;
			}

			manaShield = Math.Clamp(manaShield, 0, MaxManaShield);
			for (int i = bloodHealingEntries.Count - 1; i >= 0; i--)
			{
				bloodHealingEntries[i].TicksRemaining--;
				if (bloodHealingEntries[i].TicksRemaining <= 0)
				{
					bloodHealingEntries.RemoveAt(i);
				}
			}
			if (pendingBloodHealingThisTick > 0f)
			{
				bloodHealingEntries.Add(new BloodHealingEntry(pendingBloodHealingThisTick));
				pendingBloodHealingThisTick = 0f;
			}
			if (SecondaryClass != LeveledSecondaryClass.BloodMage)
			{
				bloodHealingEntries.Clear();
				pendingBloodHealingThisTick = 0f;
			}

			if (Main.netMode == NetmodeID.Server && progressionNetDirty)
			{
				SendProgressionSync();
				progressionNetDirty = false;
			}
			if (Main.netMode == NetmodeID.Server && combatNetDirty)
			{
				SendCombatStateSync(combatNetBroadcastDirty ? -1 : Player.whoAmI);
				combatNetDirty = false;
				combatNetBroadcastDirty = false;
			}
			reportedHitEffectsThisTick = 0;
		}

		public override void PostUpdateEquips()
		{
			if (SecondaryClass == LeveledSecondaryClass.Venomancer && ModLoader.HasMod(CalamityModName))
			{
				ApplyVenomancerStealthRegen();
			}

			if (SecondaryClass != LeveledSecondaryClass.BloodMage)
			{
				bloodMageManaCapacity = 0;
				if (Player.statLife > Player.statLifeMax2)
				{
					Player.statLife = Player.statLifeMax2;
				}
				return;
			}

			bloodMageManaCapacity = Math.Max(0, Player.statManaMax2);
			Player.statLifeMax2 += bloodMageManaCapacity;
			Player.statMana = Player.statManaMax2;
			Player.manaRegenDelay = 0;
			if (Player.statLife > Player.statLifeMax2)
			{
				Player.statLife = Player.statLifeMax2;
			}
		}

		public override void UpdateLifeRegen()
		{
			if (SecondaryClass == LeveledSecondaryClass.Guardian && guardianShield > 0)
			{
				Player.lifeRegen += Math.Max(0, Player.statDefense / GuardianShieldLifeRegenDefenseDivisor);
			}

			if (SecondaryClass != LeveledSecondaryClass.BloodMage)
			{
				return;
			}

			Player.lifeRegen += Math.Max(0, (int)Math.Round(Player.manaRegen * BloodMageManaRegenConversion));
			float healingPerTick = 0f;
			foreach (BloodHealingEntry entry in bloodHealingEntries)
			{
				healingPerTick += entry.HealingPerTick;
			}
			Player.lifeRegen += Math.Max(0, (int)Math.Round(healingPerTick * 120f));
		}

		public override bool CanUseItem(Item item)
		{
			if (IsBloodStasisActive)
			{
				return false;
			}

			if (SecondaryClass != LeveledSecondaryClass.BloodMage || item.mana <= 0 || !item.DamageType.CountsAsClass(DamageClass.Magic))
			{
				return true;
			}

			int lifeCost = (int)Math.Ceiling(Player.GetManaCost(item) * BloodMageLifeCostMultiplier);
			return lifeCost <= 0 || Player.statLife > lifeCost;
		}

		public override void OnConsumeMana(Item item, int manaConsumed)
		{
			if (SecondaryClass != LeveledSecondaryClass.BloodMage || manaConsumed <= 0 || !item.DamageType.CountsAsClass(DamageClass.Magic))
			{
				return;
			}

			Player.statMana = Math.Min(Player.statManaMax2, Player.statMana + manaConsumed);
			Player.manaRegenDelay = 0;
			int lifeCost = (int)Math.Ceiling(manaConsumed * BloodMageLifeCostMultiplier);
			Player.statLife = Math.Max(1, Player.statLife - lifeCost);
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			if (SecondaryClass == LeveledSecondaryClass.Guardian && guardianShield > 0 && info.Damage > 0)
			{
				int guardianAbsorbedDamage = Math.Min(guardianShield, info.Damage);
				guardianShield -= guardianAbsorbedDamage;
				Player.statLife += guardianAbsorbedDamage;
				if (guardianShield <= 0)
				{
					guardianShieldTicks = 0;
				}
				SendAbsorptionStateReport();
				return;
			}

			if (SecondaryClass != LeveledSecondaryClass.Archmage || manaShield <= 0 || info.Damage <= 0)
			{
				return;
			}

			int absorbedDamage = Math.Min(manaShield, info.Damage);
			manaShield -= absorbedDamage;
			Player.statLife += absorbedDamage;
			SendAbsorptionStateReport();
		}

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			if (SecondaryClass == LeveledSecondaryClass.Guardian && guardianShield > 0)
			{
				modifiers.FinalDamage *= GuardianShieldIncomingDamageMultiplier;
			}
			if (SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				modifiers.FinalDamage *= BerserkerIncomingDamageMultiplier;
			}
			if (SecondaryClass == LeveledSecondaryClass.BloodMage)
			{
				modifiers.FinalDamage *= BloodMageIncomingDamageMultiplier;
			}
		}

		public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
		{
			return IsBloodStasisActive;
		}

		public override bool FreeDodge(Player.HurtInfo info)
		{
			if (SecondaryClass != LeveledSecondaryClass.Marksman || marksmanEvadeTicks <= 0 || !info.Dodgeable)
			{
				return false;
			}

			marksmanEvadeBuffTicks = MarksmanEvadeBuffDurationTicks;
			if (!Main.dedServ)
			{
				SpawnPlayerEmpowerDust(DustID.GoldFlame, 10, 1.35f, 2.1f);
			}
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket packet = CreateRequestPacket(LeveledMessageType.ReportEvadeTriggered);
				packet.Send();
			}
			return true;
		}

		public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
		{
			if (SecondaryClass == LeveledSecondaryClass.Marksman && marksmanEvadeTicks > 0)
			{
				a *= 0.7f;
			}
			if (SecondaryClass == LeveledSecondaryClass.Marksman && marksmanEvadeBuffTicks > 0)
			{
				r = Math.Min(1f, r * 1.2f);
				g = Math.Min(1f, g * 1.15f);
				b *= 0.65f;
				fullBright = true;
			}
			if (SecondaryClass == LeveledSecondaryClass.Berserker && berserkerBloodPactTicks > 0)
			{
				r = Math.Min(1f, r * 1.3f);
				g *= 0.65f;
				b *= 0.55f;
				fullBright = true;
			}
			if (SecondaryClass == LeveledSecondaryClass.SwarmLord && hiveMindTicks > 0)
			{
				r *= 0.75f;
				g = Math.Min(1f, g * 1.35f);
				b *= 0.7f;
				fullBright = true;
			}
			if (SecondaryClass == LeveledSecondaryClass.Punisher && punishmentTicks > 0)
			{
				r = Math.Min(1f, r * 1.35f);
				g *= 0.62f;
				b *= 0.62f;
				fullBright = true;
			}
			if (IsBloodStasisActive)
			{
				r *= 0.65f;
				g *= 0.2f;
				b *= 0.25f;
			}
		}

		public override void OnRespawn()
		{
			manaShield = MaxManaShield;
			manaShieldRechargeCooldown = 0;
			bloodStasisTicks = 0;
			MarkCombatDirty(broadcast: true);
		}

		public override bool CanBuyItem(NPC vendor, Item[] shopInventory, Item item)
		{
			return item.type != ItemID.LifeforcePotion;
		}

		public override void SaveData(TagCompound tag)
		{
			tag["Level"] = Level;
			tag["Experience"] = Experience;
			tag["StatPoints"] = StatPoints;
			tag["Vitality"] = Vitality;
			tag["Power"] = Power;
			tag["Guard"] = Guard;
			tag["Focus"] = Focus;
			tag["Agility"] = Agility;
			tag["PrimaryClass"] = (int)PrimaryClass;
			tag["SecondaryClass"] = (int)SecondaryClass;
			tag["UnlockedSkills"] = new List<string>(unlockedSkills);
			tag["EquippedPassiveSkills"] = new List<string>(equippedPassiveSkills);
			tag["EquippedActiveSkill"] = equippedActiveSkill;
			tag["ManaShield"] = manaShield;
			tag["ManaShieldRechargeCooldown"] = manaShieldRechargeCooldown;
			tag["DefeatedBosses"] = new List<string>(defeatedBosses);
		}

		public override void LoadData(TagCompound tag)
		{
			Level = tag.GetInt("Level");
			Experience = tag.GetInt("Experience");
			StatPoints = tag.GetInt("StatPoints");
			Vitality = tag.GetInt("Vitality");
			Power = tag.GetInt("Power");
			Guard = tag.GetInt("Guard");
			Focus = tag.GetInt("Focus");
			Agility = tag.GetInt("Agility");
			PrimaryClass = (LeveledPrimaryClass)tag.GetInt("PrimaryClass");
			SecondaryClass = (LeveledSecondaryClass)tag.GetInt("SecondaryClass");
			unlockedSkills.Clear();
			foreach (string skillId in tag.GetList<string>("UnlockedSkills"))
			{
				UnlockSkill(skillId);
			}
			equippedPassiveSkills.Clear();
			foreach (string skillId in tag.GetList<string>("EquippedPassiveSkills"))
			{
				TogglePassiveSkill(skillId);
			}
			equippedActiveSkill = string.Empty;
			EquipActiveSkill(tag.GetString("EquippedActiveSkill"));
			manaShield = Math.Max(0, tag.GetInt("ManaShield"));
			manaShieldRechargeCooldown = Math.Max(0, tag.GetInt("ManaShieldRechargeCooldown"));
			defeatedBosses.Clear();
			foreach (string bossKey in tag.GetList<string>("DefeatedBosses"))
			{
				if (!string.IsNullOrEmpty(bossKey))
				{
					defeatedBosses.Add(bossKey);
				}
			}

			if (Level < 1)
			{
				Level = 1;
			}

			if (Experience < 0)
			{
				Experience = 0;
			}

			SanitizeStats();
			SanitizeClasses();
			EnsureSecondaryClassSkills();
			ProcessLevelUps();
			ClampLifeToMax();
			progressionNetDirty = false;
		}

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
		{
			SendProgressionSync(toWho, fromWho);
			SendCombatStateSync(toWho, fromWho);
		}

		internal void SendProgressionSync(int toWho = -1, int fromWho = -1)
		{
			ModPacket packet = Mod.GetPacket();
			packet.Write((byte)LeveledMessageType.SyncPlayerProgression);
			packet.Write((byte)Player.whoAmI);
			WriteProgression(packet);
			packet.Send(toWho, fromWho);
		}

		internal static void ReceiveProgressionSync(BinaryReader reader, int whoAmI)
		{
			int playerIndex = reader.ReadByte();
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers ||
				(Main.netMode == NetmodeID.Server && playerIndex != whoAmI))
			{
				return;
			}

			Player player = Main.player[playerIndex];
			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			if (Main.netMode == NetmodeID.Server && leveledPlayer.initialProgressionReceived)
			{
				return;
			}

			leveledPlayer.ReadProgression(reader);

			if (Main.netMode == NetmodeID.Server)
			{
				leveledPlayer.initialProgressionReceived = true;
				leveledPlayer.SendProgressionSync(-1, whoAmI);
			}
		}

		internal void SendCombatStateSync(int toWho = -1, int fromWho = -1)
		{
			ModPacket packet = Mod.GetPacket();
			packet.Write((byte)LeveledMessageType.SyncPlayerCombatState);
			packet.Write((byte)Player.whoAmI);
			WriteCombatState(packet);
			packet.Send(toWho, fromWho);
		}

		internal static void ReceiveCombatStateSync(BinaryReader reader, int whoAmI)
		{
			int playerIndex = reader.ReadByte();
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers ||
				(Main.netMode == NetmodeID.Server && playerIndex != whoAmI))
			{
				return;
			}

			LeveledPlayer leveledPlayer = Main.player[playerIndex].GetModPlayer<LeveledPlayer>();
			if (Main.netMode == NetmodeID.Server && leveledPlayer.initialCombatStateReceived)
			{
				return;
			}

			leveledPlayer.ReadCombatState(reader);
			if (Main.netMode == NetmodeID.Server)
			{
				leveledPlayer.initialCombatStateReceived = true;
				leveledPlayer.SendCombatStateSync(-1, whoAmI);
			}
		}

		private void WriteCombatState(BinaryWriter writer)
		{
			writer.Write(warriorLifeStealCooldown);
			writer.Write(guardianShield);
			writer.Write(guardianShieldCooldown);
			writer.Write(guardianShieldTicks);
			writer.Write(berserkerBloodRage);
			writer.Write(berserkerBloodRageDecayDelay);
			writer.Write(berserkerBloodPactCooldown);
			writer.Write(berserkerBloodPactTicks);
			writer.Write(berserkerBloodPactPower);
			writer.Write(shootingStarMeteorHits);
			writer.Write(shootingStarMeteorHitExpireTimer);
			writer.Write(shootingStarHitCountDelay);
			writer.Write(shootingStarDashCooldown);
			writer.Write(shootingStarDashCooldownReductionDelay);
			writer.Write(marksmanEvadeCooldown);
			writer.Write(marksmanEvadeTicks);
			writer.Write(marksmanEvadeBuffTicks);
			writer.Write(hiveMindCooldown);
			writer.Write(hiveMindTicks);
			writer.Write(punisherLastMarkedTarget);
			writer.Write(punishmentTarget);
			writer.Write(punishmentCooldown);
			writer.Write(punishmentTicks);
			writer.Write(manaShield);
			writer.Write(manaShieldRechargeCooldown);
			writer.Write(bloodStasisCooldown);
			writer.Write(bloodStasisTicks);
			writer.Write(manaInfusionCharges);
			writer.Write(manaInfusionTicks);
			writer.Write(manaInfusionCooldown);
			writer.Write(venomPulseCooldown);

			writer.Write(marksmanMarks.Count);
			foreach ((int npcIndex, MarksmanMarkEntry entry) in marksmanMarks)
			{
				writer.Write(npcIndex);
				writer.Write(entry.Stacks);
				writer.Write(entry.TicksRemaining);
				writer.Write(entry.AccumulatedDamage);
			}

			writer.Write(punisherCommandMarks.Count);
			foreach ((int npcIndex, int ticksRemaining) in punisherCommandMarks)
			{
				writer.Write(npcIndex);
				writer.Write(ticksRemaining);
			}
		}

		private void ReadCombatState(BinaryReader reader)
		{
			warriorLifeStealCooldown = Math.Max(0, reader.ReadInt32());
			guardianShield = Math.Max(0, reader.ReadInt32());
			guardianShieldCooldown = Math.Max(0, reader.ReadInt32());
			guardianShieldTicks = Math.Max(0, reader.ReadInt32());
			berserkerBloodRage = ReadFiniteClampedSingle(reader, 0f, BerserkerBloodRageMax);
			berserkerBloodRageDecayDelay = Math.Max(0, reader.ReadInt32());
			berserkerBloodPactCooldown = Math.Max(0, reader.ReadInt32());
			berserkerBloodPactTicks = Math.Max(0, reader.ReadInt32());
			berserkerBloodPactPower = ReadFiniteClampedSingle(reader, 0f, 1f);
			shootingStarMeteorHits = Math.Clamp(reader.ReadInt32(), 0, ShootingStarMeteorHitsRequired - 1);
			shootingStarMeteorHitExpireTimer = Math.Max(0, reader.ReadInt32());
			shootingStarHitCountDelay = Math.Max(0, reader.ReadInt32());
			shootingStarDashCooldown = Math.Max(0, reader.ReadInt32());
			shootingStarDashCooldownReductionDelay = Math.Max(0, reader.ReadInt32());
			marksmanEvadeCooldown = Math.Max(0, reader.ReadInt32());
			marksmanEvadeTicks = Math.Max(0, reader.ReadInt32());
			marksmanEvadeBuffTicks = Math.Max(0, reader.ReadInt32());
			hiveMindCooldown = Math.Max(0, reader.ReadInt32());
			hiveMindTicks = Math.Max(0, reader.ReadInt32());
			punisherLastMarkedTarget = reader.ReadInt32();
			punishmentTarget = reader.ReadInt32();
			punishmentCooldown = Math.Max(0, reader.ReadInt32());
			punishmentTicks = Math.Max(0, reader.ReadInt32());
			manaShield = Math.Max(0, reader.ReadInt32());
			manaShieldRechargeCooldown = Math.Max(0, reader.ReadInt32());
			bloodStasisCooldown = Math.Max(0, reader.ReadInt32());
			bloodStasisTicks = Math.Max(0, reader.ReadInt32());
			manaInfusionCharges = Math.Clamp(reader.ReadInt32(), 0, ManaInfusionMaxCharges);
			manaInfusionTicks = Math.Max(0, reader.ReadInt32());
			manaInfusionCooldown = Math.Max(0, reader.ReadInt32());
			venomPulseCooldown = Math.Max(0, reader.ReadInt32());

			marksmanMarks.Clear();
			int marksmanCount = ReadCollectionCount(reader);
			for (int i = 0; i < marksmanCount; i++)
			{
				int npcIndex = reader.ReadInt32();
				int stacks = reader.ReadInt32();
				int ticksRemaining = reader.ReadInt32();
				int accumulatedDamage = reader.ReadInt32();
				if (npcIndex >= 0 && npcIndex < Main.maxNPCs && stacks > 0 && ticksRemaining > 0)
				{
					marksmanMarks[npcIndex] = new MarksmanMarkEntry
					{
						Stacks = Math.Min(stacks, MarksmanMarkMaxStacks),
						TicksRemaining = ticksRemaining,
						AccumulatedDamage = Math.Max(0, accumulatedDamage)
					};
				}
			}

			punisherCommandMarks.Clear();
			int punisherCount = ReadCollectionCount(reader);
			for (int i = 0; i < punisherCount; i++)
			{
				int npcIndex = reader.ReadInt32();
				int ticksRemaining = reader.ReadInt32();
				if (npcIndex >= 0 && npcIndex < Main.maxNPCs && ticksRemaining > 0)
				{
					punisherCommandMarks[npcIndex] = ticksRemaining;
				}
			}

			combatNetDirty = false;
			combatNetBroadcastDirty = false;
		}

		public void RequestSpendStatPoints(int vitality, int power, int guard, int focus, int agility)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				TrySpendStatPoints(vitality, power, guard, focus, agility);
				return;
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.RequestSpendStatPoints);
			packet.Write(vitality);
			packet.Write(power);
			packet.Write(guard);
			packet.Write(focus);
			packet.Write(agility);
			packet.Send();
		}

		public void RequestAdvancePrimaryClass(LeveledPrimaryClass primaryClass)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				TryAdvancePrimaryClass(primaryClass);
				return;
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.RequestAdvancePrimaryClass);
			packet.Write((byte)primaryClass);
			packet.Send();
		}

		public void RequestAdvanceSecondaryClass(LeveledSecondaryClass secondaryClass)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				TryAdvanceSecondaryClass(secondaryClass);
				return;
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.RequestAdvanceSecondaryClass);
			packet.Write((byte)secondaryClass);
			packet.Send();
		}

		public void RequestTogglePassiveSkill(string skillId)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				TogglePassiveSkill(skillId);
				return;
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.RequestTogglePassiveSkill);
			packet.Write(skillId ?? string.Empty);
			packet.Send();
		}

		public void RequestEquipActiveSkill(string skillId)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				EquipActiveSkill(skillId);
				return;
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.RequestEquipActiveSkill);
			packet.Write(skillId ?? string.Empty);
			packet.Send();
		}

		public void RequestUseEquippedActiveSkill()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				TryUseEquippedActiveSkill();
				return;
			}

			int dashDirection = Player.controlLeft == Player.controlRight
				? Player.direction
				: Player.controlLeft ? -1 : 1;
			if (equippedActiveSkill == "shooting_star.dash")
			{
				TryUseShootingStarDash(dashDirection);
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.RequestUseActiveSkill);
			packet.Write(Main.MouseWorld.X);
			packet.Write(Main.MouseWorld.Y);
			packet.Write((sbyte)dashDirection);
			packet.Send();
		}

		internal static void ReceiveSpendStatPointsRequest(BinaryReader reader, int whoAmI)
		{
			int vitality = reader.ReadInt32();
			int power = reader.ReadInt32();
			int guard = reader.ReadInt32();
			int focus = reader.ReadInt32();
			int agility = reader.ReadInt32();
			if (TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				leveledPlayer.TrySpendStatPoints(vitality, power, guard, focus, agility);
			}
		}

		internal static void ReceiveAdvancePrimaryClassRequest(BinaryReader reader, int whoAmI)
		{
			LeveledPrimaryClass primaryClass = (LeveledPrimaryClass)reader.ReadByte();
			if (TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				leveledPlayer.TryAdvancePrimaryClass(primaryClass);
			}
		}

		internal static void ReceiveAdvanceSecondaryClassRequest(BinaryReader reader, int whoAmI)
		{
			LeveledSecondaryClass secondaryClass = (LeveledSecondaryClass)reader.ReadByte();
			if (TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				leveledPlayer.TryAdvanceSecondaryClass(secondaryClass);
			}
		}

		internal static void ReceiveTogglePassiveSkillRequest(BinaryReader reader, int whoAmI)
		{
			string skillId = reader.ReadString();
			if (skillId.Length <= MaximumSkillIdLength &&
				TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				leveledPlayer.TogglePassiveSkill(skillId);
			}
		}

		internal static void ReceiveEquipActiveSkillRequest(BinaryReader reader, int whoAmI)
		{
			string skillId = reader.ReadString();
			if (skillId.Length <= MaximumSkillIdLength &&
				TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				leveledPlayer.EquipActiveSkill(skillId);
			}
		}

		internal static void ReceiveUseActiveSkillRequest(BinaryReader reader, int whoAmI)
		{
			float aimX = reader.ReadSingle();
			float aimY = reader.ReadSingle();
			int dashDirection = Math.Sign(reader.ReadSByte());
			if (!float.IsFinite(aimX) || !float.IsFinite(aimY) ||
				!TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				return;
			}

			leveledPlayer.TryUseEquippedActiveSkill(new Vector2(aimX, aimY), dashDirection);
		}

		internal static void ReceiveNpcHitReport(BinaryReader reader, int whoAmI)
		{
			int npcIndex = reader.ReadInt32();
			int damageDone = reader.ReadInt32();
			int hitDirection = reader.ReadSByte();
			LeveledHitKind hitKind = (LeveledHitKind)reader.ReadByte();
			int attackId = reader.ReadInt32();
			if (!TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer) ||
				!leveledPlayer.TryConsumeReportedHitBudget() ||
				!TryGetReportedTarget(npcIndex, damageDone, out NPC target) ||
				!Enum.IsDefined(typeof(LeveledHitKind), hitKind))
			{
				return;
			}

			damageDone = Math.Min(damageDone, Math.Max(1, target.lifeMax));
			leveledPlayer.ApplyReportedNpcHit(target, damageDone, hitDirection, hitKind, attackId);
		}

		internal static void ReceiveProjectileHitReport(BinaryReader reader, int whoAmI)
		{
			int projectileIndex = reader.ReadInt32();
			int npcIndex = reader.ReadInt32();
			int damageDone = reader.ReadInt32();
			int hitDirection = reader.ReadSByte();
			if (!TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer) ||
				!leveledPlayer.TryConsumeReportedHitBudget() ||
				projectileIndex < 0 || projectileIndex >= Main.maxProjectiles ||
				!TryGetReportedTarget(npcIndex, damageDone, out NPC target))
			{
				return;
			}

			damageDone = Math.Min(damageDone, Math.Max(1, target.lifeMax));
			Projectile projectile = Main.projectile[projectileIndex];
			if (!projectile.active || projectile.owner != whoAmI)
			{
				return;
			}

			leveledPlayer.ApplyReportedProjectileHit(projectile, target, damageDone, hitDirection);
		}

		internal static void ReceiveAbsorptionStateReport(BinaryReader reader, int whoAmI)
		{
			int reportedGuardianShield = reader.ReadInt32();
			int reportedGuardianTicks = reader.ReadInt32();
			int reportedManaShield = reader.ReadInt32();
			if (!TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer))
			{
				return;
			}

			leveledPlayer.guardianShield = Math.Clamp(reportedGuardianShield, 0, leveledPlayer.guardianShield);
			leveledPlayer.guardianShieldTicks = Math.Clamp(reportedGuardianTicks, 0, leveledPlayer.guardianShieldTicks);
			leveledPlayer.manaShield = Math.Clamp(reportedManaShield, 0, leveledPlayer.manaShield);
			leveledPlayer.MarkCombatDirty();
		}

		internal static void ReceiveEvadeTriggeredReport(int whoAmI)
		{
			if (!TryGetRequestPlayer(whoAmI, out LeveledPlayer leveledPlayer) ||
				leveledPlayer.SecondaryClass != LeveledSecondaryClass.Marksman ||
				leveledPlayer.marksmanEvadeTicks <= 0)
			{
				return;
			}

			leveledPlayer.marksmanEvadeBuffTicks = MarksmanEvadeBuffDurationTicks;
			leveledPlayer.MarkCombatDirty();
		}

		private static bool TryGetReportedTarget(int npcIndex, int damageDone, out NPC target)
		{
			target = null;
			if (npcIndex < 0 || npcIndex >= Main.maxNPCs || damageDone <= 0)
			{
				return false;
			}

			target = Main.npc[npcIndex];
			return !target.friendly && target.type != NPCID.TargetDummy;
		}

		private ModPacket CreateRequestPacket(LeveledMessageType messageType)
		{
			ModPacket packet = Mod.GetPacket();
			packet.Write((byte)messageType);
			return packet;
		}

		private void SendAbsorptionStateReport()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
			{
				return;
			}

			ModPacket packet = CreateRequestPacket(LeveledMessageType.ReportAbsorptionState);
			packet.Write(guardianShield);
			packet.Write(guardianShieldTicks);
			packet.Write(manaShield);
			packet.Send();
		}

		private static bool TryGetRequestPlayer(int whoAmI, out LeveledPlayer leveledPlayer)
		{
			leveledPlayer = null;
			if (Main.netMode != NetmodeID.Server || whoAmI < 0 || whoAmI >= Main.maxPlayers ||
				!Main.player[whoAmI].active)
			{
				return false;
			}

			leveledPlayer = Main.player[whoAmI].GetModPlayer<LeveledPlayer>();
			return true;
		}

		private void WriteProgression(BinaryWriter writer)
		{
			writer.Write(Level);
			writer.Write(Experience);
			writer.Write(StatPoints);
			writer.Write(Vitality);
			writer.Write(Power);
			writer.Write(Guard);
			writer.Write(Focus);
			writer.Write(Agility);
			writer.Write((byte)PrimaryClass);
			writer.Write((byte)SecondaryClass);
			WriteStringCollection(writer, defeatedBosses);
			WriteStringCollection(writer, unlockedSkills);
			WriteStringCollection(writer, equippedPassiveSkills);
			writer.Write(equippedActiveSkill ?? string.Empty);
		}

		private void ReadProgression(BinaryReader reader)
		{
			Level = Math.Max(1, reader.ReadInt32());
			Experience = Math.Max(0, reader.ReadInt32());
			StatPoints = reader.ReadInt32();
			Vitality = reader.ReadInt32();
			Power = reader.ReadInt32();
			Guard = reader.ReadInt32();
			Focus = reader.ReadInt32();
			Agility = reader.ReadInt32();
			PrimaryClass = (LeveledPrimaryClass)reader.ReadByte();
			SecondaryClass = (LeveledSecondaryClass)reader.ReadByte();

			ReadStringSet(reader, defeatedBosses);
			ReadStringSet(reader, unlockedSkills);
			ReadStringList(reader, equippedPassiveSkills);
			equippedActiveSkill = reader.ReadString();

			SanitizeStats();
			SanitizeClasses();
			SanitizeSyncedSkills();
			ClampLifeToMax();
			progressionNetDirty = false;
		}

		private static void WriteStringCollection(BinaryWriter writer, ICollection<string> values)
		{
			writer.Write(values.Count);
			foreach (string value in values)
			{
				writer.Write(value ?? string.Empty);
			}
		}

		private static void ReadStringSet(BinaryReader reader, HashSet<string> destination)
		{
			destination.Clear();
			int count = ReadCollectionCount(reader);
			for (int i = 0; i < count; i++)
			{
				string value = reader.ReadString();
				if (!string.IsNullOrEmpty(value))
				{
					destination.Add(value);
				}
			}
		}

		private static void ReadStringList(BinaryReader reader, List<string> destination)
		{
			destination.Clear();
			int count = ReadCollectionCount(reader);
			for (int i = 0; i < count; i++)
			{
				destination.Add(reader.ReadString());
			}
		}

		private static int ReadCollectionCount(BinaryReader reader)
		{
			int count = reader.ReadInt32();
			if (count < 0 || count > MaximumSyncedCollectionEntries)
			{
				throw new InvalidDataException($"Invalid synced collection size: {count}.");
			}

			return count;
		}

		private static float ReadFiniteClampedSingle(BinaryReader reader, float minimum, float maximum)
		{
			float value = reader.ReadSingle();
			return float.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : minimum;
		}

		private void SanitizeSyncedSkills()
		{
			unlockedSkills.RemoveWhere(skillId => !LeveledSkillRegistry.TryGet(skillId, out _));

			HashSet<string> uniquePassives = new HashSet<string>();
			for (int i = equippedPassiveSkills.Count - 1; i >= 0; i--)
			{
				string skillId = NormalizeSkillId(equippedPassiveSkills[i]);
				if (!unlockedSkills.Contains(skillId) || !uniquePassives.Add(skillId) ||
					!LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) ||
					skill.Type != LeveledSkillType.Passive)
				{
					equippedPassiveSkills.RemoveAt(i);
				}
				else
				{
					equippedPassiveSkills[i] = skillId;
				}
			}

			while (equippedPassiveSkills.Count > MaximumEquippedPassiveSkills)
			{
				equippedPassiveSkills.RemoveAt(equippedPassiveSkills.Count - 1);
			}

			equippedActiveSkill = NormalizeSkillId(equippedActiveSkill);
			if (!unlockedSkills.Contains(equippedActiveSkill) ||
				!LeveledSkillRegistry.TryGet(equippedActiveSkill, out LeveledSkillDefinition activeSkill) ||
				activeSkill.Type != LeveledSkillType.Active)
			{
				equippedActiveSkill = string.Empty;
			}
		}

		private void MarkProgressionDirty()
		{
			if (Main.netMode == NetmodeID.Server)
			{
				progressionNetDirty = true;
			}
		}

		private void MarkCombatDirty(bool broadcast = false)
		{
			if (Main.netMode == NetmodeID.Server)
			{
				combatNetDirty = true;
				combatNetBroadcastDirty |= broadcast;
			}
		}

		private bool TryConsumeReportedHitBudget()
		{
			if (reportedHitEffectsThisTick >= MaximumReportedHitEffectsPerTick)
			{
				return false;
			}

			reportedHitEffectsThisTick++;
			return true;
		}

		private void SyncPlayerResourcesIfServer()
		{
			if (Main.netMode == NetmodeID.Server)
			{
				NetMessage.SendData(MessageID.PlayerLifeMana, number: Player.whoAmI);
				NetMessage.SendData(MessageID.PlayerMana, number: Player.whoAmI);
			}
		}

		public void AddExperience(int amount)
		{
			if (amount <= 0)
			{
				return;
			}

			Experience = (int)Math.Min(int.MaxValue, (long)Experience + amount);
			ProcessLevelUps();
			ClampLifeToMax();
			MarkProgressionDirty();
		}

		public bool TryMarkBossDefeated(string bossKey)
		{
			if (string.IsNullOrEmpty(bossKey))
			{
				return false;
			}

			bool added = defeatedBosses.Add(bossKey);
			if (added)
			{
				MarkProgressionDirty();
			}

			return added;
		}

		public void AddLevels(int levels)
		{
			if (levels <= 0)
			{
				return;
			}

			Level = (int)Math.Min(int.MaxValue, (long)Level + levels);
			StatPoints = (int)Math.Min(int.MaxValue, (long)StatPoints + ((long)StatPointsPerLevel * levels));
			ClampLifeToMax();
			MarkProgressionDirty();
		}

		public void ResetLevelProgress()
		{
			Level = 1;
			Experience = 0;
			StatPoints = 0;
			Vitality = 0;
			Power = 0;
			Guard = 0;
			Focus = 0;
			Agility = 0;
			ClampLifeToMax();
			MarkProgressionDirty();
		}

		public int AddRequiredExperiencePercent(int percent)
		{
			if (percent <= 0)
			{
				return 0;
			}

			int amount = Math.Max(1, RequiredExp * percent / 100);
			AddExperience(amount);
			return amount;
		}

		public bool TrySpendStatPoints(int vitality, int power, int guard, int focus, int agility)
		{
			if (vitality < 0 || power < 0 || guard < 0 || focus < 0 || agility < 0)
			{
				return false;
			}

			long totalCost = (long)vitality + power + guard + focus + agility;
			if (totalCost <= 0 || totalCost > StatPoints)
			{
				return false;
			}

			StatPoints -= (int)totalCost;
			Vitality = (int)Math.Min(int.MaxValue, (long)Vitality + vitality);
			Power = (int)Math.Min(int.MaxValue, (long)Power + power);
			Guard = (int)Math.Min(int.MaxValue, (long)Guard + guard);
			Focus = (int)Math.Min(int.MaxValue, (long)Focus + focus);
			Agility = (int)Math.Min(int.MaxValue, (long)Agility + agility);
			ClampLifeToMax();
			MarkProgressionDirty();
			return true;
		}

		public void ResetClasses()
		{
			PrimaryClass = LeveledPrimaryClass.None;
			ResetSecondaryClass();
			MarkProgressionDirty();
		}

		public void ResetSecondaryClass()
		{
			SecondaryClass = LeveledSecondaryClass.None;
			unlockedSkills.Clear();
			equippedPassiveSkills.Clear();
			equippedActiveSkill = string.Empty;
			manaShield = 0;
			manaShieldRechargeCooldown = 0;
			guardianShield = 0;
			guardianShieldCooldown = 0;
			guardianShieldTicks = 0;
			berserkerBloodRage = 0f;
			berserkerBloodRageDecayDelay = 0;
			berserkerBloodRageInternalCooldown = 0;
			berserkerBloodPactCooldown = 0;
			berserkerBloodPactTicks = 0;
			berserkerBloodPactPower = 0f;
			shootingStarMeteorHits = 0;
			shootingStarMeteorHitExpireTimer = 0;
			shootingStarHitCountDelay = 0;
			shootingStarDashCooldown = 0;
			shootingStarDashCooldownReductionDelay = 0;
			marksmanEvadeCooldown = 0;
			marksmanEvadeTicks = 0;
			marksmanEvadeBuffTicks = 0;
			marksmanMarks.Clear();
			bloodMageManaCapacity = 0;
			bloodHealingEntries.Clear();
			pendingBloodHealingThisTick = 0f;
			bloodStasisCooldown = 0;
			bloodStasisTicks = 0;
			manaInfusionCharges = 0;
			manaInfusionTicks = 0;
			manaInfusionCooldown = 0;
			pendingManaInfusionLifeStealByTarget.Clear();
			lastManaInfusionAttackId = -1;
			venomancerToxinApplyCooldown = 0;
			venomPulseCooldown = 0;
			Player.statLife = Math.Min(Player.statLife, MaxLife);
			MarkProgressionDirty();
			MarkCombatDirty(broadcast: true);
		}

		public bool TryAdvancePrimaryClass(LeveledPrimaryClass primaryClass)
		{
			if (!CanAdvancePrimaryClass || primaryClass == LeveledPrimaryClass.None || !Enum.IsDefined(typeof(LeveledPrimaryClass), primaryClass))
			{
				return false;
			}

			PrimaryClass = primaryClass;
			SecondaryClass = LeveledSecondaryClass.None;
			MarkProgressionDirty();
			return true;
		}

		public bool TryAdvanceSecondaryClass(LeveledSecondaryClass secondaryClass)
		{
			if (!CanAdvanceSecondaryClass || !IsSecondaryClassForPrimary(PrimaryClass, secondaryClass))
			{
				return false;
			}

			SecondaryClass = secondaryClass;
			UnlockSkill(GetDefaultBaseSkill(secondaryClass));
			string defaultActive = GetDefaultActiveSkill(secondaryClass);
			if (UnlockSkill(defaultActive))
			{
				EquipActiveSkill(defaultActive);
			}
			manaShield = MaxManaShield;
			MarkProgressionDirty();
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool UnlockSkill(string skillId)
		{
			skillId = NormalizeSkillId(skillId);
			bool unlocked = LeveledSkillRegistry.TryGet(skillId, out _) && unlockedSkills.Add(skillId);
			if (unlocked)
			{
				MarkProgressionDirty();
			}

			return unlocked;
		}

		public bool TogglePassiveSkill(string skillId)
		{
			skillId = NormalizeSkillId(skillId);
			if (equippedPassiveSkills.Remove(skillId))
			{
				MarkProgressionDirty();
				return true;
			}

			if (!unlockedSkills.Contains(skillId) || equippedPassiveSkills.Count >= MaximumEquippedPassiveSkills ||
				!LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) || skill.Type != LeveledSkillType.Passive)
			{
				return false;
			}

			equippedPassiveSkills.Add(skillId);
			MarkProgressionDirty();
			return true;
		}

		public bool IsPassiveSkillEquipped(string skillId)
		{
			skillId = NormalizeSkillId(skillId);
			return equippedPassiveSkills.Contains(skillId);
		}

		public bool EquipActiveSkill(string skillId)
		{
			skillId = NormalizeSkillId(skillId);
			if (string.IsNullOrEmpty(skillId))
			{
				if (string.IsNullOrEmpty(equippedActiveSkill))
				{
					return true;
				}

				equippedActiveSkill = string.Empty;
				MarkProgressionDirty();
				return true;
			}

			if (!unlockedSkills.Contains(skillId) || !LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) || skill.Type != LeveledSkillType.Active)
			{
				return false;
			}

			equippedActiveSkill = skillId;
			MarkProgressionDirty();
			return true;
		}

		public bool TryUseEquippedActiveSkill()
		{
			return !string.IsNullOrEmpty(equippedActiveSkill) &&
				LeveledSkillRegistry.TryGet(equippedActiveSkill, out LeveledSkillDefinition skill) &&
				skill.Type == LeveledSkillType.Active && skill.Activate != null && skill.Activate(Player);
		}

		private bool TryUseEquippedActiveSkill(Vector2 aimPosition, int dashDirection)
		{
			return equippedActiveSkill switch
			{
				"shooting_star.dash" => TryUseShootingStarDash(dashDirection),
				"punisher.punishment" => TryUsePunishment(aimPosition),
				_ => TryUseEquippedActiveSkill()
			};
		}

		public bool TryRechargeManaShield()
		{
			if (SecondaryClass != LeveledSecondaryClass.Archmage || manaShieldRechargeCooldown > 0 || Player.statMana <= 0)
			{
				return false;
			}

			int shieldMissing = MaxManaShield - manaShield;
			int convertedMana = Math.Min(Player.statMana, shieldMissing);
			if (convertedMana <= 0)
			{
				return false;
			}

			Player.statMana -= convertedMana;
			manaShield += convertedMana;
			manaShieldRechargeCooldown = ArchmageShieldRechargeCooldownTicks;
			SyncPlayerResourcesIfServer();
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseGuardianShield()
		{
			if (SecondaryClass != LeveledSecondaryClass.Guardian || guardianShieldCooldown > 0)
			{
				return false;
			}

			guardianShield = MaxGuardianShield;
			guardianShieldTicks = GuardianShieldDurationTicks;
			guardianShieldCooldown = GuardianShieldCooldownTicks;
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseBerserkerBloodPact()
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker || berserkerBloodPactCooldown > 0 || Player.statLife <= 1)
			{
				return false;
			}

			int lifeCost = Math.Min(Player.statLife - 1, Math.Max(1, Player.statLife / 2));
			if (lifeCost <= 0)
			{
				return false;
			}

			Player.statLife -= lifeCost;
			float sacrificeRatio = Player.statLifeMax2 > 0 ? lifeCost / (float)Player.statLifeMax2 : 0f;
			berserkerBloodPactPower = Math.Clamp(sacrificeRatio / BerserkerBloodPactMaxSacrificeRatio, 0f, 1f);
			berserkerBloodPactTicks = BerserkerBloodPactDurationTicks;
			berserkerBloodPactCooldown = BerserkerBloodPactCooldownTicks;
			if (!Main.dedServ)
			{
				SpawnPlayerEmpowerDust(DustID.Blood, 12, 1.45f, 2.25f);
			}
			SyncPlayerResourcesIfServer();
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseBloodStasis()
		{
			if (SecondaryClass != LeveledSecondaryClass.BloodMage || bloodStasisCooldown > 0 || Player.dead)
			{
				return false;
			}

			bloodStasisTicks = BloodStasisDurationTicks;
			bloodStasisCooldown = BloodStasisCooldownTicks;
			Player.velocity = Vector2.Zero;
			if (Player.mount.Active)
			{
				Player.mount.Dismount(Player);
			}
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseMarksmanEvade()
		{
			if (SecondaryClass != LeveledSecondaryClass.Marksman || marksmanEvadeCooldown > 0)
			{
				return false;
			}

			marksmanEvadeTicks = MarksmanEvadeDurationTicks;
			marksmanEvadeCooldown = MarksmanEvadeCooldownTicks;
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseShootingStarDash(int requestedDirection = 0)
		{
			if (SecondaryClass != LeveledSecondaryClass.ShootingStar || shootingStarDashCooldown > 0)
			{
				return false;
			}

			int dashDirection = requestedDirection == 0
				? Player.controlLeft == Player.controlRight
					? Player.direction
					: Player.controlLeft ? -1 : 1
				: Math.Sign(requestedDirection);
			Player.direction = dashDirection;
			Player.velocity.X = dashDirection * ShootingStarDashSpeed;
			shootingStarDashCooldown = ShootingStarDashCooldownTicks;

			for (int i = 0; !Main.dedServ && i < 12; i++)
			{
				Dust dust = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.YellowStarDust);
				dust.velocity = -Player.velocity * Main.rand.NextFloat(0.15f, 0.35f);
				dust.noGravity = true;
			}
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseHiveMind()
		{
			if (SecondaryClass != LeveledSecondaryClass.SwarmLord || hiveMindCooldown > 0)
			{
				return false;
			}

			hiveMindTicks = HiveMindDurationTicks;
			hiveMindCooldown = HiveMindCooldownTicks;
			if (!Main.dedServ)
			{
				SpawnPlayerEmpowerDust(DustID.JungleSpore, 12, 1.4f, 2f);
			}
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUsePunishment(Vector2? requestedAimPosition = null)
		{
			if (SecondaryClass != LeveledSecondaryClass.Punisher || punishmentCooldown > 0)
			{
				return false;
			}

			int targetIndex = FindPunishmentTarget(requestedAimPosition ?? Main.MouseWorld);
			if (targetIndex < 0)
			{
				return false;
			}

			punishmentTarget = targetIndex;
			punishmentTicks = PunishmentDurationTicks;
			punishmentCooldown = PunishmentCooldownTicks;
			if (!Main.dedServ)
			{
				SpawnPlayerEmpowerDust(DustID.Blood, 12, 1.4f, 2.2f);
			}
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseManaInfusion()
		{
			if (SecondaryClass != LeveledSecondaryClass.Wraith || manaInfusionCooldown > 0)
			{
				return false;
			}

			manaInfusionCharges = ManaInfusionMaxCharges;
			manaInfusionTicks = ManaInfusionDurationTicks;
			manaInfusionCooldown = ManaInfusionCooldownTicks;
			MarkCombatDirty(broadcast: true);
			return true;
		}

		public bool TryUseVenomPulse()
		{
			if (SecondaryClass != LeveledSecondaryClass.Venomancer || venomPulseCooldown > 0)
			{
				return false;
			}

			Projectile.NewProjectile(
				Player.GetSource_Misc("VenomPulse"),
				Player.Center,
				Vector2.Zero,
				ModContent.ProjectileType<VenomPulseProjectile>(),
				0,
				0f,
				Player.whoAmI);
			venomPulseCooldown = VenomPulseCooldownTicks;
			MarkCombatDirty(broadcast: true);
			return true;
		}

		private void ApplyEquippedPassiveSkills()
		{
			foreach (string skillId in equippedPassiveSkills)
			{
				if (LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) && skill.Type == LeveledSkillType.Passive)
				{
					skill.ApplyPassive?.Invoke(Player);
				}
			}
		}

		private static string NormalizeSkillId(string skillId)
		{
			return skillId switch
			{
				"templar.base" => "guardian.base",
				"templar.shield" => "guardian.shield",
				"hunter.base" => "marksman.base",
				"hunter.evade" => "marksman.evade",
				"gunner.base" => "shooting_star.base",
				_ => skillId ?? string.Empty
			};
		}

		public static LeveledSecondaryClass[] GetSecondaryClasses(LeveledPrimaryClass primaryClass)
		{
			return primaryClass switch
			{
				LeveledPrimaryClass.Warrior => [LeveledSecondaryClass.Guardian, LeveledSecondaryClass.Berserker],
				LeveledPrimaryClass.Sorcerer => [LeveledSecondaryClass.Archmage, LeveledSecondaryClass.BloodMage],
				LeveledPrimaryClass.Ranger => [LeveledSecondaryClass.ShootingStar, LeveledSecondaryClass.Marksman],
				LeveledPrimaryClass.Summoner => [LeveledSecondaryClass.SwarmLord, LeveledSecondaryClass.Punisher],
				LeveledPrimaryClass.Rogue => [LeveledSecondaryClass.Wraith, LeveledSecondaryClass.Venomancer],
				_ => []
			};
		}

		private static bool IsSecondaryClassForPrimary(LeveledPrimaryClass primaryClass, LeveledSecondaryClass secondaryClass)
		{
			return Array.IndexOf(GetSecondaryClasses(primaryClass), secondaryClass) >= 0;
		}

		private static string GetDefaultBaseSkill(LeveledSecondaryClass secondaryClass)
		{
			return secondaryClass switch
			{
				LeveledSecondaryClass.Guardian => "guardian.base",
				LeveledSecondaryClass.Berserker => "berserker.base",
				LeveledSecondaryClass.Archmage => "archmage.base",
				LeveledSecondaryClass.BloodMage => "blood_mage.base",
				LeveledSecondaryClass.ShootingStar => "shooting_star.base",
				LeveledSecondaryClass.Marksman => "marksman.base",
				LeveledSecondaryClass.SwarmLord => "swarm_lord.base",
				LeveledSecondaryClass.Punisher => "punisher.base",
				LeveledSecondaryClass.Wraith => "wraith.base",
				LeveledSecondaryClass.Venomancer => "venomancer.base",
				_ => string.Empty
			};
		}

		private static string GetDefaultActiveSkill(LeveledSecondaryClass secondaryClass)
		{
			return secondaryClass switch
			{
				LeveledSecondaryClass.Guardian => "guardian.shield",
				LeveledSecondaryClass.Berserker => "berserker.blood_pact",
				LeveledSecondaryClass.Archmage => "archmage.recharge",
				LeveledSecondaryClass.BloodMage => "blood_mage.stasis",
				LeveledSecondaryClass.ShootingStar => "shooting_star.dash",
				LeveledSecondaryClass.Marksman => "marksman.evade",
				LeveledSecondaryClass.SwarmLord => "swarm_lord.hive_mind",
				LeveledSecondaryClass.Punisher => "punisher.punishment",
				LeveledSecondaryClass.Wraith => "wraith.mana_infusion",
				LeveledSecondaryClass.Venomancer => "venomancer.venom_pulse",
				_ => string.Empty
			};
		}

		private void EnsureSecondaryClassSkills()
		{
			if (SecondaryClass == LeveledSecondaryClass.None)
			{
				return;
			}

			UnlockSkill(GetDefaultBaseSkill(SecondaryClass));
			string defaultActive = GetDefaultActiveSkill(SecondaryClass);
			if (UnlockSkill(defaultActive) && string.IsNullOrEmpty(equippedActiveSkill))
			{
				EquipActiveSkill(defaultActive);
			}
		}

		private void ProcessLevelUps()
		{
			while (Level < int.MaxValue && Experience >= RequiredExp)
			{
				Experience -= RequiredExp;
				Level++;
				StatPoints = (int)Math.Min(int.MaxValue, (long)StatPoints + StatPointsPerLevel);
			}
		}

		private void SanitizeStats()
		{
			if (StatPoints < 0)
			{
				StatPoints = 0;
			}

			if (Vitality < 0)
			{
				Vitality = 0;
			}

			if (Power < 0)
			{
				Power = 0;
			}

			if (Guard < 0)
			{
				Guard = 0;
			}

			if (Focus < 0)
			{
				Focus = 0;
			}

			if (Agility < 0)
			{
				Agility = 0;
			}
		}

		private void SanitizeClasses()
		{
			if (!Enum.IsDefined(typeof(LeveledPrimaryClass), PrimaryClass))
			{
				PrimaryClass = LeveledPrimaryClass.None;
			}

			if (!Enum.IsDefined(typeof(LeveledSecondaryClass), SecondaryClass))
			{
				SecondaryClass = LeveledSecondaryClass.None;
			}

			if (PrimaryClass == LeveledPrimaryClass.None)
			{
				SecondaryClass = LeveledSecondaryClass.None;
			}
			else if (SecondaryClass != LeveledSecondaryClass.None && !IsSecondaryClassForPrimary(PrimaryClass, SecondaryClass))
			{
				SecondaryClass = LeveledSecondaryClass.None;
			}
		}

		private void ClampLifeToMax()
		{
			int maxLife = Player.statLifeMax2 > 0 ? Player.statLifeMax2 : MaxLife;
			if (Player.statLife > maxLife)
			{
				Player.statLife = maxLife;
			}
		}

		private int GetVanillaPermanentMaxLife()
		{
			return 100 + (Player.ConsumedLifeCrystals * 20) + (Player.ConsumedLifeFruit * 5);
		}

		private float GetLeveledMaxLifePercentBonus()
		{
			float bonus = GetVitalityLifePercentBonus(Vitality);
			if (PrimaryClass == LeveledPrimaryClass.Warrior)
			{
				bonus += WarriorMaxLifePercentBonus;
			}
			if (SecondaryClass == LeveledSecondaryClass.Guardian)
			{
				bonus += GuardianMaxLifeBonus;
			}
			if (SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				bonus += BerserkerMaxLifeBonus;
			}
			return bonus;
		}

		private void ApplyStats()
		{
			Player.statDefense += GetGuardDefenseBonus(Guard);
			if (SecondaryClass == LeveledSecondaryClass.Guardian)
			{
				Player.statDefense += (int)Math.Round(Player.statDefense * (double)GuardianDefenseBonus);
			}
			if (PrimaryClass == LeveledPrimaryClass.Summoner)
			{
				Player.maxMinions += SummonerMinionSlotBonus;
			}

			Player.statManaMax2 += Focus * 2;
			Player.statManaMax2 += (int)Math.Round(Player.statManaMax2 * GetFocusManaPercentBonus(Focus));
			if (PrimaryClass == LeveledPrimaryClass.Sorcerer)
			{
				Player.statManaMax2 += (int)Math.Round(Player.statManaMax2 * SorcererMaxManaPercentBonus);
			}
			if (SecondaryClass == LeveledSecondaryClass.Archmage)
			{
				Player.statManaMax2 += (int)Math.Round(Player.statManaMax2 * ArchmageMaxManaBonus);
			}
			else if (SecondaryClass == LeveledSecondaryClass.Wraith)
			{
				Player.statManaMax2 += (int)Math.Round(Player.statManaMax2 * WraithMaxManaBonus);
			}

			Player.moveSpeed += GetAgilitySpeedBonus(Agility);
			if (PrimaryClass == LeveledPrimaryClass.Ranger)
			{
				Player.moveSpeed += RangerMoveSpeedBonus;
			}
			else if (PrimaryClass == LeveledPrimaryClass.Summoner)
			{
				Player.moveSpeed += SummonerMoveSpeedBonus;
			}
			if (SecondaryClass == LeveledSecondaryClass.Wraith)
			{
				Player.moveSpeed += WraithMoveSpeedBonus;
			}
			if (SecondaryClass == LeveledSecondaryClass.Guardian)
			{
				Player.GetDamage(DamageClass.Generic) *= GuardianDamageMultiplier;
			}

			if (PrimaryClass == LeveledPrimaryClass.Warrior)
			{
				ApplyWarriorStats();
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Sorcerer)
			{
				ApplySorcererStats();
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Ranger)
			{
				ApplyRangerStats();
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Summoner)
			{
				ApplySummonerStats();
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Rogue)
			{
				ApplyRogueStats();
				return;
			}

			ApplyGenericClassStats();
		}

		private void ApplyGenericClassStats()
		{
			Player.GetDamage(DamageClass.Generic) += GetPowerDamageBonus(Power);
			Player.GetCritChance(DamageClass.Generic) += GetFocusCritChanceBonus(Focus);
			Player.GetAttackSpeed(DamageClass.Generic) += GetAgilitySpeedBonus(Agility);
		}

		private void ApplyWarriorStats()
		{
			Player.GetDamage(DamageClass.Melee) += GetPowerDamageBonus(Power);
			Player.GetCritChance(DamageClass.Melee) += GetFocusCritChanceBonus(Focus);
			Player.GetAttackSpeed(DamageClass.Melee) += GetAgilitySpeedBonus(Agility);
			if (SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				Player.GetDamage(DamageClass.Melee) += BerserkerDamageBonus;
				Player.GetAttackSpeed(DamageClass.Melee) += BerserkerAttackSpeedBonus;
				float bloodRagePercent = GetBerserkerBloodRagePercent();
				Player.GetDamage(DamageClass.Melee) += BerserkerBloodRageMaxDamageBonus * bloodRagePercent;
				Player.GetAttackSpeed(DamageClass.Melee) += BerserkerBloodRageMaxAttackSpeedBonus * bloodRagePercent;
				Player.moveSpeed += BerserkerBloodRageMaxMoveSpeedBonus * bloodRagePercent;
				Player.GetDamage(DamageClass.Melee) += BerserkerBloodPactMaxDamageBonus * BerserkerBloodPactPower;
				Player.GetAttackSpeed(DamageClass.Melee) += BerserkerBloodPactMaxAttackSpeedBonus * BerserkerBloodPactPower;
			}
		}

		public float GetBerserkerBloodRagePercent()
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker)
			{
				return 0f;
			}

			return Math.Clamp(berserkerBloodRage / BerserkerBloodRageMax, 0f, 1f);
		}

		public float GetBerserkerCloseQuartersDamageBonus(NPC target)
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker || target == null)
			{
				return 0f;
			}

			return BerserkerCloseQuartersMaxDamageBonus * GetBerserkerCloseQuartersPercent(target);
		}

		public float GetBerserkerCloseQuartersPercent(NPC target)
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker || target == null)
			{
				return 0f;
			}

			float distance = Vector2.Distance(Player.Center, target.Center);
			if (distance <= BerserkerCloseQuartersFullBonusDistance)
			{
				return 1f;
			}

			if (distance >= BerserkerCloseQuartersMaxDistance)
			{
				return 0f;
			}

			float falloffRange = BerserkerCloseQuartersMaxDistance - BerserkerCloseQuartersFullBonusDistance;
			return Math.Clamp(1f - ((distance - BerserkerCloseQuartersFullBonusDistance) / falloffRange), 0f, 1f);
		}

		private void ApplySorcererStats()
		{
			Player.GetDamage(DamageClass.Magic) += GetPowerDamageBonus(Power);
			Player.GetDamage(DamageClass.Magic) += GetSorcererMissingManaDamageBonus();
			Player.GetCritChance(DamageClass.Generic) += GetFocusCritChanceBonus(Focus);
			Player.GetAttackSpeed(DamageClass.Generic) += GetAgilitySpeedBonus(Agility);
			if (SecondaryClass == LeveledSecondaryClass.Archmage)
			{
				Player.GetDamage(DamageClass.Magic) += GetArchmageMaxManaDamageBonus();
			}
			else if (SecondaryClass == LeveledSecondaryClass.BloodMage)
			{
				Player.GetDamage(DamageClass.Magic) *= BloodMageMagicDamageMultiplier;
			}
		}

		public float GetSorcererMissingManaDamageBonus()
		{
			if (SecondaryClass == LeveledSecondaryClass.BloodMage)
			{
				return 0f;
			}

			int missingMana = Math.Max(0, Player.statManaMax2 - Player.statMana);
			float bonus = (missingMana / SorcererMissingManaPerDamagePercent) * 0.01f;
			return Math.Min(SorcererMaxMissingManaDamageBonus, bonus);
		}

		public float GetArchmageMaxManaDamageBonus()
		{
			if (SecondaryClass != LeveledSecondaryClass.Archmage)
			{
				return 0f;
			}

			return Player.statManaMax2 / (float)ArchmageManaPerDamagePercent * 0.01f;
		}

		private void ApplyRangerStats()
		{
			Player.GetDamage(DamageClass.Ranged) += RangerDamageBonus;
			Player.GetDamage(DamageClass.Ranged) += GetPowerDamageBonus(Power);
			Player.GetCritChance(DamageClass.Ranged) += GetFocusCritChanceBonus(Focus);
			Player.GetAttackSpeed(DamageClass.Ranged) += RangerAttackSpeedBonus;
			Player.GetAttackSpeed(DamageClass.Ranged) += GetAgilitySpeedBonus(Agility);
			if (SecondaryClass == LeveledSecondaryClass.ShootingStar)
			{
				Player.GetDamage(DamageClass.Ranged) *= ShootingStarDamageMultiplier;
				Player.GetAttackSpeed(DamageClass.Ranged) += ShootingStarAttackSpeedBonus + GetShootingStarExcessCritAttackSpeedBonus();
				Player.moveSpeed += ShootingStarMoveSpeedBonus;
			}
			else if (SecondaryClass == LeveledSecondaryClass.Marksman)
			{
				Player.GetCritChance(DamageClass.Ranged) += MarksmanCritChanceBonus;
				if (marksmanEvadeBuffTicks > 0)
				{
					Player.GetDamage(DamageClass.Ranged) += MarksmanEvadeDamageBonus;
				}
			}
		}

		private void ApplySummonerStats()
		{
			Player.GetDamage(DamageClass.Summon) += GetPowerDamageBonus(Power);
			Player.GetCritChance(DamageClass.Summon) += GetFocusCritChanceBonus(Focus);
			Player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += GetAgilitySpeedBonus(Agility);
			if (SecondaryClass == LeveledSecondaryClass.SwarmLord)
			{
				Player.maxMinions += SwarmLordMinionSlotBonus;
				Player.GetDamage(DamageClass.Summon) -= SwarmLordSummonDamagePenalty;
				Player.GetDamage(DamageClass.Summon) += GetSwarmLordSlotDamageBonus();
				Player.moveSpeed += SwarmLordMoveSpeedBonus;
				if (hiveMindTicks > 0)
				{
					Player.GetDamage(DamageClass.Summon) += HiveMindSummonDamageBonus;
				}
			}
			else if (SecondaryClass == LeveledSecondaryClass.Punisher)
			{
				Player.GetDamage(DamageClass.Summon) += PunisherSummonDamageBonus;
				Player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += PunisherWhipAttackSpeedBonus;
				Player.whipRangeMultiplier += PunisherWhipRangeBonus;
			}
		}

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (SecondaryClass == LeveledSecondaryClass.Wraith && proj.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				TryApplyManaInfusion(target, ref modifiers, proj.GetGlobalProjectile<LeveledGlobalProjectile>().AttackId);
			}

			if (SecondaryClass != LeveledSecondaryClass.Punisher)
			{
				return;
			}

			if (ProjectileID.Sets.IsAWhip[proj.type])
			{
				modifiers.SourceDamage += PunisherWhipDamageBonus;
				return;
			}

			if (!IsMinionAttack(proj))
			{
				return;
			}

			if (punisherCommandMarks.ContainsKey(target.whoAmI))
			{
				modifiers.SourceDamage += PunisherCommandMarkDamageBonus;
			}
			if (punishmentTicks > 0 && punishmentTarget == target.whoAmI)
			{
				modifiers.SourceDamage += PunishmentDamageBonus;
				if (Main.rand.NextFloat(100f) < PunishmentCritChance)
				{
					modifiers.SetCrit();
				}
			}
		}

		public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (SecondaryClass == LeveledSecondaryClass.Wraith && item.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				TryApplyManaInfusion(target, ref modifiers, unchecked((int)Main.GameUpdateCount));
			}
		}

		public float GetSwarmLordSlotDamageBonus()
		{
			if (SecondaryClass != LeveledSecondaryClass.SwarmLord)
			{
				return 0f;
			}

			return Math.Min(SwarmLordMaxSlotDamageBonus, Math.Max(0f, Player.slotsMinions) * SwarmLordDamagePerUsedSlot);
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (damageDone <= 0 || target.type == NPCID.TargetDummy)
			{
				return;
			}

			if (Main.netMode == NetmodeID.MultiplayerClient && SecondaryClass == LeveledSecondaryClass.Wraith &&
				hit.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				ModPacket infusionPacket = CreateRequestPacket(LeveledMessageType.ReportNpcHit);
				infusionPacket.Write(target.whoAmI);
				infusionPacket.Write(damageDone);
				infusionPacket.Write((sbyte)Math.Clamp(hit.HitDirection, -1, 1));
				infusionPacket.Write((byte)LeveledHitKind.Rogue);
				infusionPacket.Write(proj.GetGlobalProjectile<LeveledGlobalProjectile>().AttackId);
				infusionPacket.Send();
			}
			if (Main.netMode == NetmodeID.MultiplayerClient && SecondaryClass == LeveledSecondaryClass.Berserker &&
				hit.DamageType.CountsAsClass(DamageClass.Melee))
			{
				ModPacket packet = CreateRequestPacket(LeveledMessageType.ReportNpcHit);
				packet.Write(target.whoAmI);
				packet.Write(damageDone);
				packet.Write((sbyte)Math.Clamp(hit.HitDirection, -1, 1));
				packet.Write((byte)LeveledHitKind.Melee);
				packet.Write(-1);
				packet.Send();
			}

			TryApplyBerserkerBloodRage(target, damageDone, hit.DamageType);

			if (Main.netMode == NetmodeID.MultiplayerClient &&
				((SecondaryClass == LeveledSecondaryClass.SwarmLord && hiveMindTicks > 0 && IsMinionAttack(proj)) ||
				 (SecondaryClass == LeveledSecondaryClass.Punisher && ProjectileID.Sets.IsAWhip[proj.type])))
			{
				ModPacket packet = CreateRequestPacket(LeveledMessageType.ReportProjectileHit);
				packet.Write(proj.whoAmI);
				packet.Write(target.whoAmI);
				packet.Write(damageDone);
				packet.Write((sbyte)Math.Clamp(hit.HitDirection, -1, 1));
				packet.Send();
				return;
			}

			if (SecondaryClass == LeveledSecondaryClass.SwarmLord && hiveMindTicks > 0 && IsMinionAttack(proj))
			{
				DealHiveMindSplashDamage(target, damageDone, hit.HitDirection);
			}
			else if (SecondaryClass == LeveledSecondaryClass.Punisher && ProjectileID.Sets.IsAWhip[proj.type])
			{
				punisherCommandMarks[target.whoAmI] = PunisherCommandMarkDurationTicks;
				punisherLastMarkedTarget = target.whoAmI;
			}
		}

		private void ApplyReportedProjectileHit(Projectile projectile, NPC target, int damageDone, int hitDirection)
		{
			if (SecondaryClass == LeveledSecondaryClass.SwarmLord && hiveMindTicks > 0 && IsMinionAttack(projectile))
			{
				DealHiveMindSplashDamage(target, damageDone, hitDirection);
				MarkCombatDirty();
			}
			else if (SecondaryClass == LeveledSecondaryClass.Punisher && ProjectileID.Sets.IsAWhip[projectile.type])
			{
				punisherCommandMarks[target.whoAmI] = PunisherCommandMarkDurationTicks;
				punisherLastMarkedTarget = target.whoAmI;
				MarkCombatDirty();
			}
		}

		private void ApplyRogueStats()
		{
			DamageClass rogueDamageClass = GetRogueDamageClass();
			Player.GetDamage(rogueDamageClass) += GetPowerDamageBonus(Power);
			Player.GetCritChance(rogueDamageClass) += GetFocusCritChanceBonus(Focus);
			Player.GetAttackSpeed(rogueDamageClass) += GetAgilitySpeedBonus(Agility);
		}

		private void ApplyVenomancerStealthRegen()
		{
			foreach (ModPlayer modPlayer in Player.ModPlayers)
			{
				if (modPlayer.Mod.Name != CalamityModName || modPlayer.Name != "CalamityPlayer")
				{
					continue;
				}

				Type type = modPlayer.GetType();
				const BindingFlags fieldFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
				calamityStealthGenStandstillField ??= type.GetField("stealthGenStandstill", fieldFlags);
				calamityStealthGenMovingField ??= type.GetField("stealthGenMoving", fieldFlags);
				MultiplyFloatField(calamityStealthGenStandstillField, modPlayer, VenomancerStealthRegenMultiplier);
				MultiplyFloatField(calamityStealthGenMovingField, modPlayer, VenomancerStealthRegenMultiplier);
				return;
			}
		}

		private static void MultiplyFloatField(FieldInfo field, object instance, float multiplier)
		{
			if (field?.GetValue(instance) is float value)
			{
				field.SetValue(instance, value * multiplier);
			}
		}

		public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
		{
			if (SecondaryClass == LeveledSecondaryClass.Wraith && item.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				velocity *= WraithProjectileSpeedMultiplier;
			}
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (PrimaryClass == LeveledPrimaryClass.Warrior && !modifiers.DamageType.CountsAsClass(DamageClass.Melee))
			{
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Ranger && !modifiers.DamageType.CountsAsClass(DamageClass.Ranged))
			{
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Summoner && !modifiers.DamageType.CountsAsClass(DamageClass.Summon))
			{
				return;
			}

			if (PrimaryClass == LeveledPrimaryClass.Rogue && !modifiers.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				return;
			}

			modifiers.CritDamage += GetFocusCritDamageBonus(Focus);
			if (PrimaryClass == LeveledPrimaryClass.Rogue)
			{
				modifiers.CritDamage += RogueCritDamageBonus;
			}
			if (SecondaryClass == LeveledSecondaryClass.Berserker && modifiers.DamageType.CountsAsClass(DamageClass.Melee))
			{
				modifiers.SourceDamage += GetBerserkerCloseQuartersDamageBonus(target);
			}
			if (SecondaryClass == LeveledSecondaryClass.Marksman && modifiers.DamageType.CountsAsClass(DamageClass.Ranged))
			{
				modifiers.SourceDamage += GetMarksmanDistanceDamageBonus(target);
				modifiers.CritDamage += MarksmanCritDamageBonus + GetMarksmanExcessCritDamageBonus();
			}
			if (SecondaryClass == LeveledSecondaryClass.Venomancer && modifiers.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				modifiers.FinalDamage *= VenomancerDirectDamageMultiplier;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient && damageDone > 0 && target.type != NPCID.TargetDummy &&
				SecondaryClass is LeveledSecondaryClass.Venomancer or
					LeveledSecondaryClass.Marksman or LeveledSecondaryClass.ShootingStar)
			{
				ModPacket packet = CreateRequestPacket(LeveledMessageType.ReportNpcHit);
				packet.Write(target.whoAmI);
				packet.Write(damageDone);
				packet.Write((sbyte)Math.Clamp(hit.HitDirection, -1, 1));
				packet.Write((byte)GetHitKind(hit.DamageType));
				packet.Write(-1);
				packet.Send();
			}

			if (pendingManaInfusionLifeStealByTarget.Remove(target.whoAmI, out float infusionLifeStealRatio))
			{
				if (SecondaryClass == LeveledSecondaryClass.Wraith && damageDone > 0 &&
					target.type != NPCID.TargetDummy && hit.DamageType.CountsAsClass(GetRogueDamageClass()) &&
					Player.statLife < Player.statLifeMax2)
				{
					int infusionHealAmount = (int)Math.Round(damageDone * infusionLifeStealRatio);
					if (infusionHealAmount > 0)
					{
						Player.Heal(infusionHealAmount);
					}
				}
			}
			if (Main.netMode != NetmodeID.MultiplayerClient && SecondaryClass == LeveledSecondaryClass.Venomancer && damageDone > 0 &&
				target.type != NPCID.TargetDummy && hit.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				TryApplyVenomancerToxin(target, damageDone);
			}

			if (SecondaryClass == LeveledSecondaryClass.BloodMage &&
				damageDone > 0 && target.type != NPCID.TargetDummy && Player.statLife < Player.statLifeMax2 && hit.DamageType.CountsAsClass(DamageClass.Magic))
			{
				pendingBloodHealingThisTick += damageDone * BloodMageLifeStealRatio;
			}
			if (Main.netMode != NetmodeID.MultiplayerClient && SecondaryClass == LeveledSecondaryClass.Marksman &&
				damageDone > 0 && target.type != NPCID.TargetDummy && hit.DamageType.CountsAsClass(DamageClass.Ranged))
			{
				AddMarksmanMark(target, hit, damageDone);
			}
			if (Main.netMode != NetmodeID.MultiplayerClient && SecondaryClass == LeveledSecondaryClass.ShootingStar &&
				damageDone > 0 && target.type != NPCID.TargetDummy && hit.DamageType.CountsAsClass(DamageClass.Ranged))
			{
				ProcessShootingStarHit(target, damageDone);
			}

			if (PrimaryClass != LeveledPrimaryClass.Warrior || warriorLifeStealCooldown > 0 || !hit.DamageType.CountsAsClass(DamageClass.Melee))
			{
				return;
			}

			int healFromDamage = (int)Math.Round(damageDone * WarriorLifeStealDamageRatio);
			int healCap = Math.Max(1, (int)Math.Round(Player.statLifeMax2 * WarriorLifeStealMaxLifeRatio));
			int healAmount = Math.Min(healFromDamage, healCap);
			if (healAmount <= 0 || Player.statLife >= Player.statLifeMax2)
			{
				warriorLifeStealCooldown = WarriorLifeStealCooldownTicks;
				return;
			}

			Player.Heal(healAmount);
			warriorLifeStealCooldown = WarriorLifeStealCooldownTicks;
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient && SecondaryClass == LeveledSecondaryClass.Wraith &&
				damageDone > 0 && target.type != NPCID.TargetDummy &&
				item.DamageType.CountsAsClass(GetRogueDamageClass()))
			{
				ModPacket infusionPacket = CreateRequestPacket(LeveledMessageType.ReportNpcHit);
				infusionPacket.Write(target.whoAmI);
				infusionPacket.Write(damageDone);
				infusionPacket.Write((sbyte)Math.Clamp(hit.HitDirection, -1, 1));
				infusionPacket.Write((byte)LeveledHitKind.Rogue);
				infusionPacket.Write(unchecked((int)Main.GameUpdateCount));
				infusionPacket.Send();
			}

			if (SecondaryClass == LeveledSecondaryClass.Berserker && damageDone > 0 &&
				target.type != NPCID.TargetDummy && item.DamageType.CountsAsClass(DamageClass.Melee))
			{
				TryApplyBerserkerBloodRage(target, damageDone, item.DamageType);
				if (Main.netMode == NetmodeID.MultiplayerClient)
				{
					ModPacket packet = CreateRequestPacket(LeveledMessageType.ReportNpcHit);
					packet.Write(target.whoAmI);
					packet.Write(damageDone);
					packet.Write((sbyte)Math.Clamp(hit.HitDirection, -1, 1));
					packet.Write((byte)LeveledHitKind.Melee);
					packet.Write(-1);
					packet.Send();
				}
			}
		}

		private void ApplyReportedNpcHit(NPC target, int damageDone, int hitDirection, LeveledHitKind hitKind, int attackId)
		{
			bool stateChanged = false;
			if (SecondaryClass == LeveledSecondaryClass.Wraith && hitKind == LeveledHitKind.Rogue &&
				manaInfusionTicks > 0 && manaInfusionCharges > 0 && attackId != lastManaInfusionAttackId)
			{
				lastManaInfusionAttackId = attackId;
				manaInfusionCharges--;
				if (manaInfusionCharges <= 0)
				{
					manaInfusionTicks = 0;
				}
				stateChanged = true;
			}
			if (SecondaryClass == LeveledSecondaryClass.Venomancer && hitKind == LeveledHitKind.Rogue)
			{
				stateChanged |= TryApplyVenomancerToxin(target, damageDone);
			}
			if (SecondaryClass == LeveledSecondaryClass.Berserker && hitKind == LeveledHitKind.Melee)
			{
				stateChanged |= TryApplyBerserkerBloodRage(target, damageDone);
			}
			if (SecondaryClass == LeveledSecondaryClass.Marksman && hitKind == LeveledHitKind.Ranged)
			{
				NPC.HitInfo reportedHit = new NPC.HitInfo { HitDirection = hitDirection };
				AddMarksmanMark(target, reportedHit, damageDone);
				stateChanged = true;
			}
			if (SecondaryClass == LeveledSecondaryClass.ShootingStar && hitKind == LeveledHitKind.Ranged)
			{
				ProcessShootingStarHit(target, damageDone);
				stateChanged = true;
			}

			if (stateChanged)
			{
				MarkCombatDirty();
			}
		}

		private LeveledHitKind GetHitKind(DamageClass damageClass)
		{
			if (damageClass.CountsAsClass(GetRogueDamageClass()))
			{
				return LeveledHitKind.Rogue;
			}
			if (damageClass.CountsAsClass(DamageClass.Melee))
			{
				return LeveledHitKind.Melee;
			}
			if (damageClass.CountsAsClass(DamageClass.Magic))
			{
				return LeveledHitKind.Magic;
			}
			if (damageClass.CountsAsClass(DamageClass.Ranged))
			{
				return LeveledHitKind.Ranged;
			}
			if (damageClass.CountsAsClass(DamageClass.Summon))
			{
				return LeveledHitKind.Summon;
			}
			return LeveledHitKind.Other;
		}

		private void TryApplyManaInfusion(NPC target, ref NPC.HitModifiers modifiers, int attackId)
		{
			if (manaInfusionTicks <= 0 || manaInfusionCharges <= 0 || Player.statMana <= 0 ||
				target.type == NPCID.TargetDummy || attackId == lastManaInfusionAttackId)
			{
				return;
			}

			lastManaInfusionAttackId = attackId;
			int manaSpent = Math.Min(Player.statMana, Math.Max(1, (int)Math.Ceiling(Player.statMana * ManaInfusionCurrentManaCostRatio)));
			Player.statMana -= manaSpent;
			Player.manaRegenDelay = Math.Max(Player.manaRegenDelay, 60);
			manaInfusionCharges--;
			if (manaInfusionCharges <= 0)
			{
				manaInfusionTicks = 0;
			}

			modifiers.FinalDamage *= 1f + (manaSpent * ManaInfusionDamageBonusPerMana);
			float fullStrengthManaCost = Math.Max(1f, Player.statManaMax2 * ManaInfusionCurrentManaCostRatio);
			float infusionStrength = Math.Clamp(manaSpent / fullStrengthManaCost, 0f, 1f);
			pendingManaInfusionLifeStealByTarget[target.whoAmI] = ManaInfusionMaxLifeStealRatio * infusionStrength;
		}

		private void UpdateBerserkerBloodRage()
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker)
			{
				berserkerBloodRage = 0f;
				berserkerBloodRageDecayDelay = 0;
				berserkerBloodRageInternalCooldown = 0;
				return;
			}

			if (berserkerBloodRageInternalCooldown > 0)
			{
				berserkerBloodRageInternalCooldown--;
			}

			if (berserkerBloodRageDecayDelay > 0)
			{
				berserkerBloodRageDecayDelay--;
				return;
			}

			berserkerBloodRage = Math.Max(0f, berserkerBloodRage - BerserkerBloodRageDecayPerTick);
		}

		private void UpdateMarksmanEffects()
		{
			if (SecondaryClass != LeveledSecondaryClass.Marksman)
			{
				marksmanEvadeCooldown = 0;
				marksmanEvadeTicks = 0;
				marksmanEvadeBuffTicks = 0;
				marksmanMarks.Clear();
				return;
			}

			if (marksmanEvadeCooldown > 0)
			{
				marksmanEvadeCooldown--;
			}
			if (marksmanEvadeTicks > 0)
			{
				marksmanEvadeTicks--;
			}
			if (marksmanEvadeBuffTicks > 0)
			{
				marksmanEvadeBuffTicks--;
				Lighting.AddLight(Player.Center, 0.55f, 0.45f, 0.12f);
				if (!Main.dedServ && marksmanEvadeBuffTicks % 4 == 0)
				{
					SpawnPlayerEmpowerDust(DustID.GoldFlame, 2, 1.18f, 1.45f);
				}
			}

			foreach (int npcIndex in new List<int>(marksmanMarks.Keys))
			{
				MarksmanMarkEntry entry = marksmanMarks[npcIndex];
				entry.TicksRemaining--;
				if (entry.TicksRemaining <= 0 || npcIndex < 0 || npcIndex >= Main.maxNPCs || !Main.npc[npcIndex].active)
				{
					marksmanMarks.Remove(npcIndex);
				}
			}
		}

		private void UpdateShootingStarEffects()
		{
			if (SecondaryClass != LeveledSecondaryClass.ShootingStar)
			{
				shootingStarMeteorHits = 0;
				shootingStarMeteorHitExpireTimer = 0;
				shootingStarHitCountDelay = 0;
				shootingStarDashCooldown = 0;
				shootingStarDashCooldownReductionDelay = 0;
				return;
			}

			if (shootingStarHitCountDelay > 0)
			{
				shootingStarHitCountDelay--;
			}
			if (shootingStarMeteorHitExpireTimer > 0)
			{
				shootingStarMeteorHitExpireTimer--;
				if (shootingStarMeteorHitExpireTimer <= 0)
				{
					shootingStarMeteorHits = 0;
				}
			}
			if (shootingStarDashCooldown > 0)
			{
				shootingStarDashCooldown--;
			}
			if (shootingStarDashCooldownReductionDelay > 0)
			{
				shootingStarDashCooldownReductionDelay--;
			}
		}

		private void UpdateSwarmLordEffects()
		{
			if (SecondaryClass != LeveledSecondaryClass.SwarmLord)
			{
				hiveMindCooldown = 0;
				hiveMindTicks = 0;
				return;
			}

			if (hiveMindCooldown > 0)
			{
				hiveMindCooldown--;
			}
			if (hiveMindTicks > 0)
			{
				hiveMindTicks--;
				Lighting.AddLight(Player.Center, 0.12f, 0.55f, 0.22f);
				if (!Main.dedServ && hiveMindTicks % 4 == 0)
				{
					SpawnPlayerEmpowerDust(DustID.JungleSpore, 2, 1.22f, 1.3f);
				}
			}
		}

		private void UpdatePunisherEffects()
		{
			if (SecondaryClass != LeveledSecondaryClass.Punisher)
			{
				punisherCommandMarks.Clear();
				punisherLastMarkedTarget = -1;
				punishmentTarget = -1;
				punishmentCooldown = 0;
				punishmentTicks = 0;
				return;
			}

			if (punishmentCooldown > 0)
			{
				punishmentCooldown--;
			}

			foreach (int npcIndex in new List<int>(punisherCommandMarks.Keys))
			{
				int ticksRemaining = punisherCommandMarks[npcIndex] - 1;
				if (ticksRemaining <= 0 || !IsValidTarget(npcIndex))
				{
					punisherCommandMarks.Remove(npcIndex);
					continue;
				}

				punisherCommandMarks[npcIndex] = ticksRemaining;
				if (!Main.dedServ && ticksRemaining % 12 == 0)
				{
					NPC markedTarget = Main.npc[npcIndex];
					Dust dust = Dust.NewDustDirect(markedTarget.position, markedTarget.width, markedTarget.height, DustID.Blood);
					dust.velocity *= 0.15f;
					dust.noGravity = true;
				}
			}

			if (punishmentTicks <= 0)
			{
				punishmentTarget = -1;
				return;
			}

			punishmentTicks--;
			Lighting.AddLight(Player.Center, 0.58f, 0.08f, 0.05f);
			if (!Main.dedServ && punishmentTicks % 4 == 0)
			{
				SpawnPlayerEmpowerDust(DustID.Blood, 2, 1.22f, 1.45f);
			}
			if (!IsValidTarget(punishmentTarget))
			{
				Vector2 previousPosition = punishmentTarget >= 0 && punishmentTarget < Main.maxNPCs
					? Main.npc[punishmentTarget].Center
					: Player.Center;
				punishmentTarget = FindNearestEnemy(previousPosition, 1200f);
				if (punishmentTarget < 0)
				{
					punishmentTicks = 0;
					return;
				}
			}

			if (!Main.dedServ && punishmentTicks % 6 == 0)
			{
				NPC target = Main.npc[punishmentTarget];
				Dust dust = Dust.NewDustDirect(target.position, target.width, target.height, DustID.Torch);
				dust.color = Color.Red;
				dust.scale = 1.25f;
				dust.noGravity = true;
			}
		}

		private void DealHiveMindSplashDamage(NPC primaryTarget, int damageDone, int hitDirection)
		{
			int splashDamage = Math.Max(1, (int)Math.Round(damageDone * HiveMindSplashDamageRatio));
			float radiusSquared = HiveMindSplashRadius * HiveMindSplashRadius;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC target = Main.npc[i];
				if (i == primaryTarget.whoAmI || !target.CanBeChasedBy(Player) || target.type == NPCID.TargetDummy ||
					Vector2.DistanceSquared(primaryTarget.Center, target.Center) > radiusSquared)
				{
					continue;
				}

				int direction = target.Center.X >= primaryTarget.Center.X ? 1 : -1;
				target.SimpleStrikeNPC(splashDamage, direction == 0 ? hitDirection : direction, crit: false, knockBack: 0f,
					damageType: DamageClass.Generic, damageVariation: false, luck: 0f, noPlayerInteraction: true);
				for (int j = 0; !Main.dedServ && j < 3; j++)
				{
					Dust dust = Dust.NewDustDirect(target.position, target.width, target.height, DustID.JungleSpore);
					dust.noGravity = true;
				}
			}
		}

		private int FindPunishmentTarget(Vector2 aimPosition)
		{
			int aimedTarget = FindNearestEnemy(aimPosition, PunishmentTargetSearchRadius);
			if (aimedTarget >= 0)
			{
				return aimedTarget;
			}

			return IsValidTarget(punisherLastMarkedTarget) ? punisherLastMarkedTarget : -1;
		}

		private int FindNearestEnemy(Vector2 position, float maxDistance)
		{
			int nearestTarget = -1;
			float nearestDistanceSquared = maxDistance * maxDistance;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC target = Main.npc[i];
				if (!target.CanBeChasedBy(Player))
				{
					continue;
				}

				float distanceSquared = Vector2.DistanceSquared(position, target.Center);
				if (distanceSquared <= nearestDistanceSquared)
				{
					nearestDistanceSquared = distanceSquared;
					nearestTarget = i;
				}
			}

			return nearestTarget;
		}

		private static bool IsValidTarget(int npcIndex)
		{
			return npcIndex >= 0 && npcIndex < Main.maxNPCs && Main.npc[npcIndex].CanBeChasedBy();
		}

		private static bool IsMinionAttack(Projectile projectile)
		{
			return !ProjectileID.Sets.IsAWhip[projectile.type] &&
				(projectile.minion || projectile.sentry || ProjectileID.Sets.MinionShot[projectile.type] ||
					projectile.DamageType.CountsAsClass(DamageClass.Summon));
		}

		private float GetShootingStarExcessCritAttackSpeedBonus()
		{
			float excessCritChance = Math.Max(0f, Player.GetTotalCritChance(DamageClass.Ranged) - 100f);
			return Math.Min(ShootingStarMaxExcessCritAttackSpeedBonus, excessCritChance * 0.01f);
		}

		private void ProcessShootingStarHit(NPC target, int damageDone)
		{
			if (shootingStarDashCooldown > 0 && shootingStarDashCooldownReductionDelay <= 0)
			{
				shootingStarDashCooldown = Math.Max(0, shootingStarDashCooldown - ShootingStarDashCooldownReductionTicks);
				shootingStarDashCooldownReductionDelay = ShootingStarDashCooldownReductionDelayTicks;
			}

			if (shootingStarHitCountDelay > 0)
			{
				return;
			}

			shootingStarHitCountDelay = 1;
			shootingStarMeteorHits++;
			shootingStarMeteorHitExpireTimer = ShootingStarMeteorHitExpireTicks;
			if (shootingStarMeteorHits < ShootingStarMeteorHitsRequired)
			{
				return;
			}

			shootingStarMeteorHits = 0;
			shootingStarMeteorHitExpireTimer = 0;
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				return;
			}

			Vector2 spawnPosition = target.Center + new Vector2(Main.rand.NextFloat(-48f, 48f), -500f);
			Vector2 velocity = target.Center - spawnPosition;
			velocity = velocity.SafeNormalize(Vector2.UnitY) * 14f;
			int meteorDamage = Math.Max(1, (int)Math.Round(damageDone * ShootingStarMeteorDamageRatio));
			Projectile.NewProjectile(
				Player.GetSource_Misc("ShootingStarMeteor"),
				spawnPosition,
				velocity,
				ModContent.ProjectileType<ShootingStarMeteorProjectile>(),
				meteorDamage,
				0f,
				Player.whoAmI);
		}

		private float GetMarksmanDistanceDamageBonus(NPC target)
		{
			if (SecondaryClass != LeveledSecondaryClass.Marksman || target == null)
			{
				return 0f;
			}

			float distance = Vector2.Distance(Player.Center, target.Center);
			if (distance <= MarksmanDistanceBonusStart)
			{
				return 0f;
			}
			if (distance >= MarksmanDistanceBonusEnd)
			{
				return MarksmanDistanceMaxDamageBonus;
			}

			float range = MarksmanDistanceBonusEnd - MarksmanDistanceBonusStart;
			return MarksmanDistanceMaxDamageBonus * Math.Clamp((distance - MarksmanDistanceBonusStart) / range, 0f, 1f);
		}

		private float GetMarksmanExcessCritDamageBonus()
		{
			float excessCritChance = Math.Max(0f, Player.GetTotalCritChance(DamageClass.Ranged) - 100f);
			return excessCritChance * 0.01f;
		}

		private void AddMarksmanMark(NPC target, NPC.HitInfo hit, int damageDone)
		{
			int npcIndex = target.whoAmI;
			if (!marksmanMarks.TryGetValue(npcIndex, out MarksmanMarkEntry entry))
			{
				entry = new MarksmanMarkEntry();
				marksmanMarks[npcIndex] = entry;
			}

			entry.Stacks++;
			entry.TicksRemaining = MarksmanMarkDurationTicks;
			entry.AccumulatedDamage += damageDone;
			if (entry.Stacks < MarksmanMarkMaxStacks)
			{
				return;
			}

			int detonationDamage = Math.Max(1, (int)Math.Round(entry.AccumulatedDamage * MarksmanMarkDetonationDamageRatio));
			marksmanMarks.Remove(npcIndex);
			target.SimpleStrikeNPC(detonationDamage, hit.HitDirection, crit: false, knockBack: 0f, damageType: DamageClass.Ranged, damageVariation: false, luck: 0f, noPlayerInteraction: true);
		}

		private void UpdateWraithEffects()
		{
			if (SecondaryClass != LeveledSecondaryClass.Wraith)
			{
				manaInfusionCharges = 0;
				manaInfusionTicks = 0;
				manaInfusionCooldown = 0;
				pendingManaInfusionLifeStealByTarget.Clear();
				lastManaInfusionAttackId = -1;
				return;
			}

			if (manaInfusionCooldown > 0)
			{
				manaInfusionCooldown--;
			}
			if (manaInfusionTicks > 0)
			{
				manaInfusionTicks--;
				if (manaInfusionTicks <= 0)
				{
					manaInfusionCharges = 0;
				}
			}
		}

		private void UpdateVenomancerEffects()
		{
			if (SecondaryClass != LeveledSecondaryClass.Venomancer)
			{
				venomancerToxinApplyCooldown = 0;
				venomPulseCooldown = 0;
				return;
			}

			if (venomancerToxinApplyCooldown > 0)
			{
				venomancerToxinApplyCooldown--;
			}
			if (venomPulseCooldown > 0)
			{
				venomPulseCooldown--;
			}
		}

		private bool TryApplyVenomancerToxin(NPC target, int damageDone)
		{
			if (SecondaryClass != LeveledSecondaryClass.Venomancer || damageDone <= 0 ||
				target.type == NPCID.TargetDummy || venomancerToxinApplyCooldown > 0)
			{
				return false;
			}

			venomancerToxinApplyCooldown = VenomancerToxinApplyCooldownTicks;
			target.GetGlobalNPC<LeveledGlobalNPC>().AddToxin(Player.whoAmI, damageDone);
			return true;
		}

		private void UpdateBloodStasis()
		{
			if (SecondaryClass != LeveledSecondaryClass.BloodMage)
			{
				bloodStasisCooldown = 0;
				bloodStasisTicks = 0;
				return;
			}

			if (bloodStasisCooldown > 0)
			{
				bloodStasisCooldown--;
			}
			if (bloodStasisTicks > 0)
			{
				bloodStasisTicks--;
			}
		}

		private void UpdateGuardianShield()
		{
			if (SecondaryClass != LeveledSecondaryClass.Guardian)
			{
				guardianShield = 0;
				guardianShieldCooldown = 0;
				guardianShieldTicks = 0;
				return;
			}

			if (guardianShieldCooldown > 0)
			{
				guardianShieldCooldown--;
			}

			if (guardianShieldTicks > 0)
			{
				guardianShieldTicks--;
				if (guardianShieldTicks <= 0)
				{
					guardianShield = 0;
				}
			}
			else
			{
				guardianShield = 0;
			}
		}

		private void AddBerserkerBloodRage(int amount)
		{
			berserkerBloodRage = Math.Clamp(berserkerBloodRage + amount, 0f, BerserkerBloodRageMax);
			berserkerBloodRageDecayDelay = BerserkerBloodRageDecayDelayTicks;
		}

		private bool TryApplyBerserkerBloodRage(NPC target, int damageDone, DamageClass damageType)
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker || damageDone <= 0 ||
				target.type == NPCID.TargetDummy || !damageType.CountsAsClass(DamageClass.Melee))
			{
				return false;
			}

			return TryApplyBerserkerBloodRage(target, damageDone);
		}

		private bool TryApplyBerserkerBloodRage(NPC target, int damageDone)
		{
			if (berserkerBloodRageInternalCooldown > 0)
			{
				return false;
			}

			berserkerBloodRageInternalCooldown = BerserkerBloodRageInternalCooldownTicks;
			HealFromBerserkerBloodRage(target, damageDone);
			AddBerserkerBloodRage(IsBossOrBossPart(target) ? BerserkerBloodRageBossGain : BerserkerBloodRageGain);
			return true;
		}

		private void HealFromBerserkerBloodRage(NPC target, int damageDone)
		{
			if (Player.statLife >= Player.statLifeMax2)
			{
				return;
			}

			float bloodRagePercent = GetBerserkerBloodRagePercent();
			float lifeStealRatio = BerserkerBaseLifeStealRatio +
				(BerserkerBloodRageMaxLifeStealBonus * bloodRagePercent) +
				(BerserkerBloodPactMaxLifeStealBonus * BerserkerBloodPactPower);
			int healFromDamage = (int)Math.Round(damageDone * lifeStealRatio);
			if (healFromDamage > 0)
			{
				Player.Heal(healFromDamage);
			}
		}

		private void UpdateBerserkerBloodPact()
		{
			if (SecondaryClass != LeveledSecondaryClass.Berserker)
			{
				berserkerBloodPactCooldown = 0;
				berserkerBloodPactTicks = 0;
				berserkerBloodPactPower = 0f;
				return;
			}

			if (berserkerBloodPactCooldown > 0)
			{
				berserkerBloodPactCooldown--;
			}

			if (berserkerBloodPactTicks > 0)
			{
				berserkerBloodPactTicks--;
				Lighting.AddLight(Player.Center, 0.62f, 0.10f, 0.04f);
				if (!Main.dedServ && berserkerBloodPactTicks % 4 == 0)
				{
					SpawnPlayerEmpowerDust(DustID.Blood, 2, 1.28f, 1.55f);
				}
				if (berserkerBloodPactTicks <= 0)
				{
					berserkerBloodPactPower = 0f;
				}
			}
		}

		private void SpawnPlayerEmpowerDust(int dustId, int count, float scale, float speed, Color? color = null)
		{
			for (int i = 0; i < count; i++)
			{
				Dust dust = Dust.NewDustDirect(Player.position, Player.width, Player.height, dustId);
				Vector2 dustCenter = dust.position + new Vector2(4f, 4f);
				Vector2 awayFromPlayer = dustCenter - Player.Center;
				if (awayFromPlayer.LengthSquared() < 0.001f)
				{
					float angle = Main.rand.NextFloat(MathHelper.TwoPi);
					awayFromPlayer = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
				}

				dust.velocity = awayFromPlayer.SafeNormalize(Vector2.UnitY) * speed + (Player.velocity * 0.15f);
				dust.noGravity = true;
				dust.scale = scale;
				if (color.HasValue)
				{
					dust.color = color.Value;
				}
			}
		}

		private static bool IsBossOrBossPart(NPC target)
		{
			if (target.boss)
			{
				return true;
			}

			return target.realLife >= 0 && target.realLife < Main.maxNPCs && Main.npc[target.realLife].active && Main.npc[target.realLife].boss;
		}

		private static DamageClass GetRogueDamageClass()
		{
			if (ModLoader.TryGetMod(CalamityModName, out Mod calamity) && calamity.TryFind(CalamityRogueDamageClassName, out DamageClass rogueDamageClass))
			{
				return rogueDamageClass;
			}

			return DamageClass.Throwing;
		}

		public static int GetRequiredExperience(int level)
		{
			if (level < 1)
			{
				level = 1;
			}

			long previousLevels = (long)level - 1L;
			if (previousLevels > 6500L)
			{
				return int.MaxValue;
			}

			long requiredExperience = 500L + (50L * previousLevels) + (50L * previousLevels * previousLevels);
			return (int)Math.Min(int.MaxValue, requiredExperience);
		}

		public static int GetMilestoneCount(int stat)
		{
			return Math.Max(0, stat / MilestoneSize);
		}

		public static int GetVitalityFlatLifeBonus(int vitality)
		{
			return vitality * 5;
		}

		public static float GetVitalityLifePercentBonus(int vitality)
		{
			return GetMilestoneCount(vitality) * VitalityLifePercentPerMilestone;
		}

		public static float GetPowerDamageBonus(int power)
		{
			return (power * PowerDamagePercentPerPoint) + (GetMilestoneCount(power) * PowerDamagePercentPerMilestone);
		}

		public static int GetGuardDefenseBonus(int guard)
		{
			return guard + (GetMilestoneCount(guard) * GuardDefensePerMilestone);
		}

		public static float GetFocusCritChanceBonus(int focus)
		{
			return focus * FocusCritChancePerPoint;
		}

		public static float GetFocusManaPercentBonus(int focus)
		{
			return GetMilestoneCount(focus) * FocusManaPercentPerMilestone;
		}

		public static float GetFocusCritDamageBonus(int focus)
		{
			return GetMilestoneCount(focus) * FocusCritDamagePercentPerMilestone;
		}

		public static float GetAgilitySpeedBonus(int agility)
		{
			return (agility * AgilitySpeedPercentPerPoint) + (GetMilestoneCount(agility) * AgilitySpeedPercentPerMilestone);
		}
	}
}
