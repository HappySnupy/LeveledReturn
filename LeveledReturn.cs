using System.IO;
using LeveledReturn.ModPlayers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LeveledReturn
{
	internal enum LeveledMessageType : byte
	{
		SyncPlayerProgression,
		RequestSpendStatPoints,
		RequestAdvancePrimaryClass,
		RequestAdvanceSecondaryClass,
		RequestTogglePassiveSkill,
		RequestEquipActiveSkill,
		SyncPlayerCombatState,
		RequestUseActiveSkill,
		ReportNpcHit,
		ReportProjectileHit,
		ReportAbsorptionState,
		ReportEvadeTriggered
	}

	public class LeveledReturn : Mod
	{
		public static ModKeybind ToggleStatsKeybind { get; private set; }
		public static ModKeybind UseActiveSkillKeybind { get; private set; }

		public override void Load()
		{
			ToggleStatsKeybind = KeybindLoader.RegisterKeybind(this, "Toggle Stats", "P");
			UseActiveSkillKeybind = KeybindLoader.RegisterKeybind(this, "Use Active Skill", "O");
		}

		public override void Unload()
		{
			ToggleStatsKeybind = null;
			UseActiveSkillKeybind = null;
		}

		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			try
			{
				LeveledMessageType messageType = (LeveledMessageType)reader.ReadByte();
				switch (messageType)
				{
					case LeveledMessageType.SyncPlayerProgression:
						LeveledPlayer.ReceiveProgressionSync(reader, whoAmI);
						break;
					case LeveledMessageType.RequestSpendStatPoints:
						LeveledPlayer.ReceiveSpendStatPointsRequest(reader, whoAmI);
						break;
					case LeveledMessageType.RequestAdvancePrimaryClass:
						LeveledPlayer.ReceiveAdvancePrimaryClassRequest(reader, whoAmI);
						break;
					case LeveledMessageType.RequestAdvanceSecondaryClass:
						LeveledPlayer.ReceiveAdvanceSecondaryClassRequest(reader, whoAmI);
						break;
					case LeveledMessageType.RequestTogglePassiveSkill:
						LeveledPlayer.ReceiveTogglePassiveSkillRequest(reader, whoAmI);
						break;
					case LeveledMessageType.RequestEquipActiveSkill:
						LeveledPlayer.ReceiveEquipActiveSkillRequest(reader, whoAmI);
						break;
					case LeveledMessageType.SyncPlayerCombatState:
						LeveledPlayer.ReceiveCombatStateSync(reader, whoAmI);
						break;
					case LeveledMessageType.RequestUseActiveSkill:
						LeveledPlayer.ReceiveUseActiveSkillRequest(reader, whoAmI);
						break;
					case LeveledMessageType.ReportNpcHit:
						LeveledPlayer.ReceiveNpcHitReport(reader, whoAmI);
						break;
					case LeveledMessageType.ReportProjectileHit:
						LeveledPlayer.ReceiveProjectileHitReport(reader, whoAmI);
						break;
					case LeveledMessageType.ReportAbsorptionState:
						LeveledPlayer.ReceiveAbsorptionStateReport(reader, whoAmI);
						break;
					case LeveledMessageType.ReportEvadeTriggered:
						LeveledPlayer.ReceiveEvadeTriggeredReport(whoAmI);
						break;
					default:
						Logger.Warn($"Ignored unknown packet type {(byte)messageType} from {whoAmI}.");
						break;
				}
			}
			catch (IOException exception)
			{
				Logger.Warn($"Ignored malformed packet from {whoAmI}: {exception.Message}");
			}
		}
	}
}
