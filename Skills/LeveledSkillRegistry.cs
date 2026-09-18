using System;
using System.Collections.Generic;
using LeveledReturn.ModPlayers;
using Terraria;
using Terraria.Localization;

namespace LeveledReturn.Skills
{
	public enum LeveledSkillType
	{
		Base,
		Passive,
		Active
	}

	public sealed class LeveledSkillDefinition
	{
		public string Id { get; }
		public string DisplayName => Language.GetTextValue($"Mods.LeveledReturn.Skills.{LocalizationKey}.DisplayName");
		public string Description => Language.GetTextValue($"Mods.LeveledReturn.Skills.{LocalizationKey}.Description");
		public LeveledSkillType Type { get; }
		public Action<Player> ApplyPassive { get; }
		public Func<Player, bool> Activate { get; }
		private string LocalizationKey { get; }

		public LeveledSkillDefinition(string id, string localizationKey, LeveledSkillType type, Action<Player> applyPassive = null, Func<Player, bool> activate = null)
		{
			Id = id;
			LocalizationKey = localizationKey;
			Type = type;
			ApplyPassive = applyPassive;
			Activate = activate;
		}
	}

	public static class LeveledSkillRegistry
	{
		private static readonly Dictionary<string, LeveledSkillDefinition> Skills = new();

		static LeveledSkillRegistry()
		{
			Register(new("guardian.base", "GuardianBase", LeveledSkillType.Base));
			Register(new("guardian.shield", "GuardianShield", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseGuardianShield()));
			Register(new("berserker.base", "BerserkerBase", LeveledSkillType.Base));
			Register(new("berserker.blood_pact", "BloodPact", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseBerserkerBloodPact()));
			Register(new("archmage.base", "ArchmageBase", LeveledSkillType.Base));
			Register(new("archmage.recharge", "ManaShieldRecharge", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryRechargeManaShield()));
			Register(new("blood_mage.base", "BloodMageBase", LeveledSkillType.Base));
			Register(new("blood_mage.stasis", "BloodStasis", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseBloodStasis()));
			Register(new("shooting_star.base", "ShootingStarBase", LeveledSkillType.Base));
			Register(new("shooting_star.dash", "StarDash", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseShootingStarDash()));
			Register(new("marksman.base", "MarksmanBase", LeveledSkillType.Base));
			Register(new("marksman.evade", "Evade", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseMarksmanEvade()));
			Register(new("swarm_lord.base", "SwarmLordBase", LeveledSkillType.Base));
			Register(new("swarm_lord.hive_mind", "HiveMind", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseHiveMind()));
			Register(new("punisher.base", "PunisherBase", LeveledSkillType.Base));
			Register(new("punisher.punishment", "Punishment", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUsePunishment()));
			Register(new("wraith.base", "WraithBase", LeveledSkillType.Base));
			Register(new("wraith.mana_infusion", "ManaInfusion", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseManaInfusion()));
			Register(new("venomancer.base", "VenomancerBase", LeveledSkillType.Base));
			Register(new("venomancer.venom_pulse", "VenomPulse", LeveledSkillType.Active,
				activate: player => player.GetModPlayer<LeveledPlayer>().TryUseVenomPulse()));
		}

		public static void Register(LeveledSkillDefinition skill)
		{
			if (skill != null && !string.IsNullOrWhiteSpace(skill.Id))
			{
				Skills[skill.Id] = skill;
			}
		}

		public static bool TryGet(string id, out LeveledSkillDefinition skill)
		{
			return Skills.TryGetValue(id ?? string.Empty, out skill);
		}
	}
}
