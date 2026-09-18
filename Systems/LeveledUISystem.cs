using System;
using System.Collections.Generic;
using LeveledReturn.Configs;
using LeveledReturn.Globals;
using LeveledReturn.ModPlayers;
using LeveledReturn.Skills;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace LeveledReturn.Systems
{
	public class LeveledUISystem : ModSystem
	{
		private const int StatsPanelWidth = 460;
		private const int StatsPanelHeight = 700;
		private const int StatsPanelContentWidth = StatsPanelWidth - 32;
		private static readonly string[] StatKeys = ["Vitality", "Power", "Guard", "Focus", "Agility"];
		private static readonly LeveledPrimaryClass[] PrimaryClasses = [
			LeveledPrimaryClass.Warrior,
			LeveledPrimaryClass.Sorcerer,
			LeveledPrimaryClass.Ranger,
			LeveledPrimaryClass.Summoner,
			LeveledPrimaryClass.Rogue
		];

		private readonly int[] pendingStats = new int[5];
		private Vector2 statsPanelPosition = new(420f, 220f);
		private bool statsPanelVisible;
		private bool draggingStatsPanel;
		private int draggingResourceBar = -1;
		private Vector2 dragOffset;
		private LeveledPrimaryClass pendingPrimaryClass = LeveledPrimaryClass.None;
		private LeveledSecondaryClass pendingSecondaryClass = LeveledSecondaryClass.None;
		private bool showSkillsTab;
		private string hoverTooltipText;

		public override void UpdateUI(GameTime gameTime)
		{
			if (LeveledReturn.ToggleStatsKeybind?.JustPressed == true)
			{
				statsPanelVisible = !statsPanelVisible;
			}
			if (LeveledReturn.UseActiveSkillKeybind?.JustPressed == true && Main.LocalPlayer.active)
			{
				Main.LocalPlayer.GetModPlayer<LeveledPlayer>().RequestUseEquippedActiveSkill();
			}
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			layers.Insert(0, new LegacyGameInterfaceLayer(
				"LeveledReturn: Class Combat Ranges",
				DrawClassCombatRanges,
				InterfaceScaleType.Game));

			int resourceBarIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Resource Bars"));
			if (resourceBarIndex != -1)
			{
				layers.Insert(resourceBarIndex, new LegacyGameInterfaceLayer(
					"LeveledReturn: Resource Bars",
					DrawResourceBars,
					InterfaceScaleType.UI));
			}

			int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
			if (mouseTextIndex != -1)
			{
				layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
					"LeveledReturn: Mana Infusion Charges",
					DrawManaInfusionCharges,
					InterfaceScaleType.Game));
				layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
					"LeveledReturn: Marksman Marks",
					DrawMarksmanMarks,
					InterfaceScaleType.Game));
				layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
					"LeveledReturn: Shooting Star Meteor Counter",
					DrawShootingStarMeteorCounter,
					InterfaceScaleType.Game));
				layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
					"LeveledReturn: Toxin Stacks",
					DrawToxinStacks,
					InterfaceScaleType.Game));
				layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
					"LeveledReturn: Stats Panel",
					DrawStatsPanel,
					InterfaceScaleType.UI));
			}
		}

		private bool DrawResourceBars()
		{
			Player player = Main.LocalPlayer;
			if (!player.active)
			{
				return true;
			}

			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			SpriteBatch spriteBatch = Main.spriteBatch;
			Texture2D pixel = TextureAssets.MagicPixel.Value;

			LeveledClientConfig config = ModContent.GetInstance<LeveledClientConfig>();
			Rectangle lifeBar = GetResourceBarRectangle(new Vector2(config.LifeBarX, config.LifeBarY), 300, 32);
			Rectangle manaBar = GetResourceBarRectangle(new Vector2(config.ManaBarX, config.ManaBarY), 300, 32);
			Rectangle experienceBar = GetResourceBarRectangle(new Vector2(config.ExperienceBarX, config.ExperienceBarY), 300, 32);

			HandleResourceBarDragging(lifeBar, manaBar, experienceBar);
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Archmage)
			{
				DrawArchmageLifeBar(spriteBatch, pixel, lifeBar, player, leveledPlayer);
			}
			else
			{
				DrawResourceBar(spriteBatch, pixel, lifeBar, player.statLife, player.statLifeMax2, new Color(205, 40, 45), new Color(255, 96, 96), $"{player.statLife}/{player.statLifeMax2}");
			}
			DrawSorcererDamageGauge(spriteBatch, pixel, leveledPlayer, lifeBar);
			DrawWarriorLifeStealGauge(spriteBatch, pixel, leveledPlayer, lifeBar);
			DrawGuardianShieldGauge(spriteBatch, pixel, leveledPlayer, lifeBar);
			DrawBerserkerBloodRageGauge(spriteBatch, pixel, leveledPlayer, lifeBar);
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.BloodMage)
			{
				string bloodText = UI("Resource.BloodCasting", leveledPlayer.BloodMageManaCapacity, leveledPlayer.PendingBloodHealing);
				DrawResourceBar(spriteBatch, pixel, manaBar, 1, 1, new Color(116, 24, 48), new Color(232, 76, 108), bloodText);
			}
			else
			{
				DrawResourceBar(spriteBatch, pixel, manaBar, player.statMana, player.statManaMax2, new Color(48, 84, 212), new Color(106, 142, 255), $"{player.statMana}/{player.statManaMax2}");
			}
			DrawExperienceBar(spriteBatch, pixel, experienceBar, leveledPlayer.Level, leveledPlayer.Experience, leveledPlayer.RequiredExp);
			DrawActiveSkillIcon(spriteBatch, pixel, experienceBar, leveledPlayer);

			return true;
		}

		private static void DrawActiveSkillIcon(SpriteBatch spriteBatch, Texture2D pixel, Rectangle experienceBar, LeveledPlayer leveledPlayer)
		{
			string skillId = leveledPlayer.EquippedActiveSkill;
			if (string.IsNullOrEmpty(skillId) || !LeveledSkillRegistry.TryGet(skillId, out _))
			{
				return;
			}

			const int iconSize = 32;
			const int iconGap = 8;
			Rectangle frame = new(experienceBar.Right + iconGap, experienceBar.Y + ((experienceBar.Height - iconSize) / 2), iconSize, iconSize);
			Rectangle iconArea = new(frame.X + 3, frame.Y + 3, frame.Width - 6, frame.Height - 6);

			DrawRect(spriteBatch, pixel, frame, new Color(12, 14, 22, 230));
			DrawBorder(spriteBatch, pixel, frame, new Color(174, 186, 224, 220));

			int iconItemType = GetActiveSkillIconItem(skillId);
			Main.instance.LoadItem(iconItemType);
			Texture2D icon = TextureAssets.Item[iconItemType].Value;
			Rectangle iconSource = Main.itemAnimations[iconItemType]?.GetFrame(icon) ?? icon.Frame();
			float scale = Math.Min(iconArea.Width / (float)iconSource.Width, iconArea.Height / (float)iconSource.Height);
			Vector2 iconPosition = iconArea.Center.ToVector2();
			spriteBatch.Draw(icon, iconPosition, iconSource, Color.White, 0f, iconSource.Size() * 0.5f, scale, SpriteEffects.None, 0f);

			if (leveledPlayer.TryGetActiveSkillCooldown(skillId, out int remainingTicks, out int totalTicks) &&
				remainingTicks > 0 && totalTicks > 0)
			{
				float cooldownRatio = Math.Clamp(remainingTicks / (float)totalTicks, 0f, 1f);
				int coveredHeight = (int)Math.Ceiling(iconArea.Height * cooldownRatio);
				if (coveredHeight > 0)
				{
					Rectangle cooldownCover = new(iconArea.X, iconArea.Bottom - coveredHeight, iconArea.Width, coveredHeight);
					DrawRect(spriteBatch, pixel, cooldownCover, new Color(0, 0, 0, 185));
				}
			}
		}

		private static int GetActiveSkillIconItem(string skillId)
		{
			return skillId switch
			{
				"guardian.shield" => ItemID.CobaltShield,
				"berserker.blood_pact" => ItemID.FeralClaws,
				"archmage.recharge" => ItemID.ManaCrystal,
				"blood_mage.stasis" => ItemID.Heart,
				"shooting_star.dash" => ItemID.Starfury,
				"marksman.evade" => ItemID.WoodenArrow,
				"swarm_lord.hive_mind" => ItemID.BeeGun,
				"punisher.punishment" => ItemID.BlandWhip,
				"wraith.mana_infusion" => ItemID.FallenStar,
				"venomancer.venom_pulse" => ItemID.FlaskofVenom,
				_ => ItemID.ManaCrystal
			};
		}

		private bool DrawManaInfusionCharges()
		{
			Player player = Main.LocalPlayer;
			if (!player.active || player.dead)
			{
				return true;
			}

			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			if (leveledPlayer.SecondaryClass != LeveledSecondaryClass.Wraith ||
				leveledPlayer.ManaInfusionTicks <= 0 || leveledPlayer.ManaInfusionCharges <= 0)
			{
				return true;
			}

			const int iconSize = 16;
			const int iconGap = 2;
			int chargeCount = Math.Clamp(leveledPlayer.ManaInfusionCharges, 1, LeveledPlayer.ManaInfusionMaxCharges);
			int rowWidth = (chargeCount * iconSize) + ((chargeCount - 1) * iconGap);
			Vector2 anchor = player.Top - Main.screenPosition + new Vector2(0f, -30f);
			int startX = (int)Math.Round(anchor.X - (rowWidth / 2f));
			int y = (int)Math.Round(anchor.Y);
			float opacity = leveledPlayer.ManaInfusionTicks <= 180 && leveledPlayer.ManaInfusionTicks / 10 % 2 == 0 ? 0.35f : 1f;
			Main.instance.LoadItem(ItemID.ManaCrystal);
			Texture2D manaStar = TextureAssets.Item[ItemID.ManaCrystal].Value;
			Rectangle source = new(0, 0, manaStar.Width, manaStar.Height);

			for (int i = 0; i < chargeCount; i++)
			{
				Rectangle destination = new(startX + (i * (iconSize + iconGap)), y, iconSize, iconSize);
				Main.spriteBatch.Draw(manaStar, destination, source, Color.White * opacity);
			}

			return true;
		}

		private bool DrawShootingStarMeteorCounter()
		{
			Player player = Main.LocalPlayer;
			if (!player.active || player.dead)
			{
				return true;
			}

			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			if (leveledPlayer.SecondaryClass != LeveledSecondaryClass.ShootingStar)
			{
				return true;
			}

			int hitCount = Math.Clamp(leveledPlayer.ShootingStarMeteorHits, 0, LeveledPlayer.ShootingStarMeteorHitsRequired - 1);
			if (hitCount <= 0)
			{
				return true;
			}

			Main.instance.LoadItem(ItemID.MusketBall);
			Texture2D bulletTexture = TextureAssets.Item[ItemID.MusketBall].Value;
			DrawShootingStarMeteorCounterRow(Main.spriteBatch, TextureAssets.MagicPixel.Value, bulletTexture, player, hitCount);
			return true;
		}

		private static void DrawShootingStarMeteorCounterRow(SpriteBatch spriteBatch, Texture2D pixel, Texture2D bulletTexture, Player player, int hitCount)
		{
			const int iconSize = 16;
			const int iconGap = 2;
			int rowWidth = (hitCount * iconSize) + ((hitCount - 1) * iconGap);
			Vector2 anchor = player.Top - Main.screenPosition + new Vector2(0f, -30f);
			Rectangle source = new(0, 0, bulletTexture.Width, bulletTexture.Height);
			int startX = (int)Math.Round(anchor.X - (rowWidth / 2f));
			int y = (int)Math.Round(anchor.Y);
			float fade = hitCount >= LeveledPlayer.ShootingStarMeteorHitsRequired - 1 ? 1f : 0.86f;
			for (int i = 0; i < hitCount; i++)
			{
				Rectangle destination = new(startX + (i * (iconSize + iconGap)), y, iconSize, iconSize);
				spriteBatch.Draw(bulletTexture, destination, source, Color.White * fade);
			}
		}

		private bool DrawMarksmanMarks()
		{
			Player player = Main.LocalPlayer;
			if (!player.active)
			{
				return true;
			}

			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			if (leveledPlayer.SecondaryClass != LeveledSecondaryClass.Marksman)
			{
				return true;
			}

			SpriteBatch spriteBatch = Main.spriteBatch;
			Texture2D pixel = TextureAssets.MagicPixel.Value;
			Texture2D arrowTexture = TextureAssets.Item[ItemID.WoodenArrow].Value;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || npc.life <= 0 || !leveledPlayer.TryGetMarksmanMark(i, out int stacks, out int ticksRemaining))
				{
					continue;
				}

				DrawMarksmanMarkRow(spriteBatch, pixel, arrowTexture, npc, stacks, ticksRemaining);
			}

			return true;
		}

		private static void DrawMarksmanMarkRow(SpriteBatch spriteBatch, Texture2D pixel, Texture2D arrowTexture, NPC npc, int stacks, int ticksRemaining)
		{
			const int iconSize = 14;
			const int iconGap = 2;
			int stackCount = Math.Clamp(stacks, 1, LeveledPlayer.MarksmanMarkMaxStacks);
			int rowWidth = (stackCount * iconSize) + ((stackCount - 1) * iconGap);
			float fade = ticksRemaining < 180 ? MathHelper.Lerp(0.38f, 0.88f, ticksRemaining / 180f) : 0.88f;
			if (ticksRemaining < 120 && ticksRemaining / 10 % 2 == 0)
			{
				fade *= 0.65f;
			}

			Vector2 anchor = npc.Top - Main.screenPosition + new Vector2(0f, -18f);
			Rectangle source = new(0, 0, arrowTexture.Width, arrowTexture.Height);
			int startX = (int)Math.Round(anchor.X - (rowWidth / 2f));
			int y = (int)Math.Round(anchor.Y);
			for (int i = 0; i < stackCount; i++)
			{
				Rectangle destination = new(startX + (i * (iconSize + iconGap)), y, iconSize, iconSize);
				DrawRect(spriteBatch, pixel, new Rectangle(destination.X - 1, destination.Y - 1, destination.Width + 2, destination.Height + 2), new Color(8, 10, 16, 120) * fade);
				spriteBatch.Draw(arrowTexture, destination, source, Color.White * fade);
			}
		}

		private bool DrawToxinStacks()
		{
			Player player = Main.LocalPlayer;
			if (!player.active || player.GetModPlayer<LeveledPlayer>().SecondaryClass != LeveledSecondaryClass.Venomancer)
			{
				return true;
			}

			Texture2D venomTexture = TextureAssets.Item[ItemID.FlaskofVenom].Value;
			Rectangle source = new(0, 0, venomTexture.Width, venomTexture.Height);
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || npc.life <= 0 ||
					!npc.GetGlobalNPC<LeveledGlobalNPC>().TryGetToxinInfo(player.whoAmI, out int stacks, out int ticksRemaining))
				{
					continue;
				}

				const int iconSize = 14;
				const int iconGap = 2;
				int rowWidth = (stacks * iconSize) + ((stacks - 1) * iconGap);
				Vector2 anchor = npc.Top - Main.screenPosition + new Vector2(0f, -18f);
				int startX = (int)Math.Round(anchor.X - rowWidth / 2f);
				float opacity = ticksRemaining < 120 && ticksRemaining / 10 % 2 == 0 ? 0.45f : 0.9f;
				for (int stack = 0; stack < stacks; stack++)
				{
					Rectangle destination = new(startX + stack * (iconSize + iconGap), (int)Math.Round(anchor.Y), iconSize, iconSize);
					Main.spriteBatch.Draw(venomTexture, destination, source, Color.White * opacity);
				}
			}
			return true;
		}

		private static void DrawArchmageLifeBar(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, Player player, LeveledPlayer leveledPlayer)
		{
			Texture2D frameTexture = TextureAssets.InventoryBack.Value;
			DrawSlicedTexture(spriteBatch, frameTexture, rectangle, Color.White * 0.92f, 8);

			Rectangle inner = new(rectangle.X + 6, rectangle.Y + 6, rectangle.Width - 12, rectangle.Height - 12);
			DrawRect(spriteBatch, pixel, inner, new Color(20, 22, 28, 220));
			int leftWidth = inner.Width / 2;
			Rectangle lifeArea = new(inner.X, inner.Y, leftWidth, inner.Height);
			Rectangle shieldArea = new(inner.X + leftWidth, inner.Y, inner.Width - leftWidth, inner.Height);

			DrawSegmentFill(spriteBatch, pixel, lifeArea, player.statLife, player.statLifeMax2, new Color(205, 40, 45), new Color(255, 96, 96));
			DrawSegmentFill(spriteBatch, pixel, shieldArea, leveledPlayer.ManaShield, leveledPlayer.MaxManaShield, new Color(38, 92, 224), new Color(112, 196, 255));
			DrawRect(spriteBatch, pixel, new Rectangle(shieldArea.X, inner.Y, 2, inner.Height), new Color(210, 225, 255, 180));
			DrawBorder(spriteBatch, pixel, inner, new Color(8, 8, 10, 210));
			DrawCenteredTextFitted(spriteBatch, UI("Resource.HealthShield", player.statLife, player.statLifeMax2, leveledPlayer.ManaShield, leveledPlayer.MaxManaShield), inner, Color.White, 0.72f);
		}

		private static void DrawSegmentFill(SpriteBatch spriteBatch, Texture2D pixel, Rectangle area, int current, int max, Color fill, Color shine)
		{
			max = Math.Max(1, max);
			current = Math.Clamp(current, 0, max);
			int width = area.Width * current / max;
			if (width <= 0)
			{
				return;
			}

			Rectangle filled = new(area.X, area.Y, width, area.Height);
			DrawRect(spriteBatch, pixel, filled, fill);
			DrawRect(spriteBatch, pixel, new Rectangle(filled.X, filled.Y, filled.Width, Math.Max(1, filled.Height / 2)), shine * 0.45f);
			DrawRect(spriteBatch, pixel, new Rectangle(filled.Right - 1, filled.Y, 1, filled.Height), Color.White * 0.45f);
		}

		private static void DrawSorcererDamageGauge(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle lifeBar)
		{
			if (leveledPlayer.PrimaryClass != LeveledPrimaryClass.Sorcerer)
			{
				return;
			}

			const int gaugeWidth = 116;
			const int gap = 8;
			int gaugeX = lifeBar.X - gaugeWidth - gap;
			if (gaugeX < 0)
			{
				gaugeX = lifeBar.Right + gap;
			}

			Rectangle gauge = new(gaugeX, lifeBar.Y, gaugeWidth, lifeBar.Height);
			float bonus = leveledPlayer.GetSorcererMissingManaDamageBonus();
			int current = (int)Math.Round(bonus * 1000f);
			int max = (int)Math.Round(LeveledPlayer.SorcererMaxMissingManaDamageBonus * 1000f);
			string text = UI("Resource.Arcane", FormatPercent(bonus * 100f));

			DrawResourceBar(spriteBatch, pixel, gauge, current, max, new Color(122, 44, 214), new Color(220, 142, 255), text);
			DrawRect(spriteBatch, pixel, new Rectangle(gauge.X + 6, gauge.Y + 6, gauge.Width - 12, 2), new Color(238, 204, 255, 110));
		}

		private static void DrawWarriorLifeStealGauge(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle lifeBar)
		{
			if (leveledPlayer.PrimaryClass != LeveledPrimaryClass.Warrior)
			{
				return;
			}

			const int gaugeWidth = 116;
			const int gap = 8;
			int gaugeX = lifeBar.X - gaugeWidth - gap;
			if (gaugeX < 0)
			{
				gaugeX = lifeBar.Right + gap;
			}

			int readyTicks = LeveledPlayer.WarriorLifeStealCooldownTicks - leveledPlayer.WarriorLifeStealCooldown;
			readyTicks = Math.Clamp(readyTicks, 0, LeveledPlayer.WarriorLifeStealCooldownTicks);
			string text = leveledPlayer.WarriorLifeStealCooldown <= 0
				? UI("Resource.DrainReady")
				: UI("Resource.DrainCooldown", leveledPlayer.WarriorLifeStealCooldown / 60f);
			Rectangle gauge = new(gaugeX, lifeBar.Y, gaugeWidth, lifeBar.Height);

			DrawResourceBar(spriteBatch, pixel, gauge, readyTicks, LeveledPlayer.WarriorLifeStealCooldownTicks, new Color(156, 28, 64), new Color(255, 92, 124), text);
			DrawRect(spriteBatch, pixel, new Rectangle(gauge.X + 6, gauge.Y + 6, gauge.Width - 12, 2), new Color(255, 188, 196, 110));
		}

		private static void DrawBerserkerBloodRageGauge(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle lifeBar)
		{
			if (leveledPlayer.SecondaryClass != LeveledSecondaryClass.Berserker)
			{
				return;
			}

			const int gaugeWidth = 136;
			const int gap = 8;
			int gaugeX = lifeBar.Right + gap;
			if (gaugeX + gaugeWidth > Main.screenWidth)
			{
				gaugeX = lifeBar.X - gaugeWidth - gap;
			}

			Rectangle gauge = new(gaugeX, lifeBar.Y + lifeBar.Height + 6, gaugeWidth, lifeBar.Height);
			string text = UI("Resource.BloodRage", leveledPlayer.BerserkerBloodRage);
			DrawResourceBar(spriteBatch, pixel, gauge, leveledPlayer.BerserkerBloodRage, LeveledPlayer.BerserkerBloodRageMax, new Color(128, 14, 26), new Color(255, 72, 54), text);
			DrawRect(spriteBatch, pixel, new Rectangle(gauge.X + 6, gauge.Y + 6, gauge.Width - 12, 2), new Color(255, 172, 128, 110));
		}

		private static void DrawGuardianShieldGauge(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle lifeBar)
		{
			if (leveledPlayer.SecondaryClass != LeveledSecondaryClass.Guardian)
			{
				return;
			}

			const int gaugeWidth = 136;
			const int gap = 8;
			int gaugeX = lifeBar.Right + gap;
			if (gaugeX + gaugeWidth > Main.screenWidth)
			{
				gaugeX = lifeBar.X - gaugeWidth - gap;
			}

			Rectangle gauge = new(gaugeX, lifeBar.Y + lifeBar.Height + 6, gaugeWidth, lifeBar.Height);
			string text = leveledPlayer.GuardianShield > 0
				? UI("Resource.ShieldValue", leveledPlayer.GuardianShield)
				: UI("Resource.ShieldReady");
			if (leveledPlayer.GuardianShield <= 0 && leveledPlayer.GuardianShieldCooldown > 0)
			{
				text = UI("Resource.ShieldCooldown", leveledPlayer.GuardianShieldCooldown / 60f);
			}
			DrawResourceBar(spriteBatch, pixel, gauge, leveledPlayer.GuardianShield, Math.Max(1, leveledPlayer.MaxGuardianShield), new Color(210, 178, 76), new Color(255, 236, 144), text);
			DrawRect(spriteBatch, pixel, new Rectangle(gauge.X + 6, gauge.Y + 6, gauge.Width - 12, 2), new Color(255, 245, 180, 110));
		}

		private bool DrawClassCombatRanges()
		{
			Player player = Main.LocalPlayer;
			if (!player.active || player.dead)
			{
				return true;
			}

			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			SpriteBatch spriteBatch = Main.spriteBatch;
			Texture2D pixel = TextureAssets.MagicPixel.Value;
			Vector2 center = player.Center - Main.screenPosition;
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				DrawCircleOutline(spriteBatch, pixel, center, LeveledPlayer.BerserkerCloseQuartersFullBonusDistance, new Color(255, 84, 64, 42), 2f, 96);
				DrawCircleOutline(spriteBatch, pixel, center, LeveledPlayer.BerserkerCloseQuartersMaxDistance, new Color(255, 84, 64, 24), 2f, 144);
			}
			else if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Marksman)
			{
				DrawCircleOutline(spriteBatch, pixel, center, LeveledPlayer.MarksmanDistanceBonusStart, new Color(255, 210, 80, 42), 2f, 192);
				DrawCircleOutline(spriteBatch, pixel, center, LeveledPlayer.MarksmanDistanceBonusEnd, new Color(255, 210, 80, 24), 2f, 360);
			}
			return true;
		}

		private bool DrawStatsPanel()
		{
			if (!statsPanelVisible || !Main.LocalPlayer.active)
			{
				return true;
			}

			hoverTooltipText = null;
			Player player = Main.LocalPlayer;
			LeveledPlayer leveledPlayer = player.GetModPlayer<LeveledPlayer>();
			SpriteBatch spriteBatch = Main.spriteBatch;
			Texture2D pixel = TextureAssets.MagicPixel.Value;
			statsPanelPosition.X = MathHelper.Clamp(statsPanelPosition.X, 0f, Math.Max(0, Main.screenWidth - StatsPanelWidth));
			statsPanelPosition.Y = MathHelper.Clamp(statsPanelPosition.Y, 0f, Math.Max(0, Main.screenHeight - StatsPanelHeight));
			Rectangle panel = new((int)statsPanelPosition.X, (int)statsPanelPosition.Y, StatsPanelWidth, StatsPanelHeight);
			Rectangle dragHandle = new(panel.X + 10, panel.Y + 8, panel.Width - 62, 42);
			Rectangle closeButton = new(panel.Right - 46, panel.Y + 10, 32, 32);

			HandleDragging(panel, dragHandle);

			DrawPanel(spriteBatch, pixel, panel);
			DrawButton(spriteBatch, pixel, closeButton, "X", true);
			DrawLeftTextFitted(spriteBatch, showSkillsTab ? UI("Tabs.Skills") : UI("Tabs.Attributes"), new Rectangle(panel.X + 20, panel.Y + 13, 240, 36), Color.Gold, 1.15f);
			DrawLeftTextFitted(spriteBatch, UI("Common.Level", leveledPlayer.Level), new Rectangle(panel.Right - 176, panel.Y + 14, 116, 34), Color.White, 0.94f);
			Rectangle attributesTab = new(panel.X + 20, panel.Y + 58, 120, 32);
			Rectangle skillsTab = new(panel.X + 150, panel.Y + 58, 120, 32);
			DrawTabButton(spriteBatch, pixel, attributesTab, UI("Tabs.Attributes"), !showSkillsTab);
			DrawTabButton(spriteBatch, pixel, skillsTab, UI("Tabs.Skills"), showSkillsTab);

			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				if (attributesTab.Contains(Main.mouseX, Main.mouseY))
				{
					showSkillsTab = false;
				}
				else if (skillsTab.Contains(Main.mouseX, Main.mouseY))
				{
					showSkillsTab = true;
				}
			}

			if (showSkillsTab)
			{
				DrawSkillsTab(spriteBatch, pixel, leveledPlayer, panel);
				if (Main.mouseLeft && Main.mouseLeftRelease && closeButton.Contains(Main.mouseX, Main.mouseY))
				{
					statsPanelVisible = false;
				}
				if (panel.Contains(Main.mouseX, Main.mouseY))
				{
					Main.LocalPlayer.mouseInterface = true;
				}
				DrawHoverTooltip(spriteBatch, pixel);
				return true;
			}

			DrawLeftTextFitted(spriteBatch, UI("Common.Points", AvailablePendingPoints(leveledPlayer)), new Rectangle(panel.Right - 172, panel.Y + 60, 148, 28), Color.White, 0.82f);
			DrawPrimaryClassAdvancement(spriteBatch, pixel, leveledPlayer, new Rectangle(panel.X + 16, panel.Y + 102, StatsPanelContentWidth, 92));

			int rowY = panel.Y + 208;
			for (int i = 0; i < StatKeys.Length; i++)
			{
				DrawStatRow(spriteBatch, pixel, leveledPlayer, i, panel.X + 16, rowY + (i * 48));
			}

			DrawBonusSummary(spriteBatch, pixel, leveledPlayer, new Rectangle(panel.X + 16, panel.Y + 458, StatsPanelContentWidth, 150));

			Rectangle applyButton = new(panel.X + 86, panel.Bottom - 54, 132, 36);
			Rectangle resetButton = new(panel.X + 242, panel.Bottom - 54, 132, 36);
			bool hasPending = PendingTotal() > 0;
			DrawButton(spriteBatch, pixel, applyButton, UI("Common.Apply"), hasPending);
			DrawButton(spriteBatch, pixel, resetButton, UI("Common.Reset"), hasPending);

			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				if (closeButton.Contains(Main.mouseX, Main.mouseY))
				{
					statsPanelVisible = false;
				}
				else if (hasPending && applyButton.Contains(Main.mouseX, Main.mouseY))
				{
					leveledPlayer.RequestSpendStatPoints(pendingStats[0], pendingStats[1], pendingStats[2], pendingStats[3], pendingStats[4]);
					ClearPendingStats();
				}
				else if (hasPending && resetButton.Contains(Main.mouseX, Main.mouseY))
				{
					ClearPendingStats();
				}
			}

			if (panel.Contains(Main.mouseX, Main.mouseY))
			{
				Main.LocalPlayer.mouseInterface = true;
			}

			DrawHoverTooltip(spriteBatch, pixel);
			return true;
		}

		private void DrawSkillsTab(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle panel)
		{
			DrawSecondaryClassAdvancement(spriteBatch, pixel, leveledPlayer, new Rectangle(panel.X + 16, panel.Y + 104, StatsPanelContentWidth, 140));
			DrawStatRowBackground(spriteBatch, pixel, new Rectangle(panel.X + 16, panel.Y + 258, StatsPanelContentWidth, 220));
			DrawLeftTextFitted(spriteBatch, UI("Skills.BaseAbility"), new Rectangle(panel.X + 30, panel.Y + 270, 400, 28), Color.Gold, 0.86f);

			foreach (string skillId in leveledPlayer.UnlockedSkills)
			{
				if (!LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) || skill.Type != LeveledSkillType.Base)
				{
					continue;
				}

				Rectangle baseAbility = new(panel.X + 30, panel.Y + 304, 400, 36);
				DrawButton(spriteBatch, pixel, baseAbility, skill.DisplayName, false);
				if (baseAbility.Contains(Main.mouseX, Main.mouseY))
				{
					QueueTooltip(skill.Description);
				}
				break;
			}

			DrawLeftTextFitted(spriteBatch, UI("Skills.PassiveSlots", leveledPlayer.EquippedPassiveSkills.Count, LeveledPlayer.MaximumEquippedPassiveSkills), new Rectangle(panel.X + 30, panel.Y + 350, 400, 28), Color.Gold, 0.86f);
			int passiveY = panel.Y + 386;
			int passiveIndex = 0;
			foreach (string skillId in leveledPlayer.UnlockedSkills)
			{
				if (!LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) || skill.Type != LeveledSkillType.Passive)
				{
					continue;
				}

				bool equipped = leveledPlayer.IsPassiveSkillEquipped(skillId);
				Rectangle button = new(panel.X + 30, passiveY + (passiveIndex * 44), 400, 36);
				DrawButton(spriteBatch, pixel, button, $"{(equipped ? UI("Common.On") : UI("Common.Off"))} {skill.DisplayName}", true);
				if (Main.mouseLeft && Main.mouseLeftRelease && button.Contains(Main.mouseX, Main.mouseY))
				{
					leveledPlayer.RequestTogglePassiveSkill(skillId);
				}
				if (button.Contains(Main.mouseX, Main.mouseY))
				{
					QueueTooltip(skill.Description);
				}
				passiveIndex++;
			}

			if (passiveIndex == 0)
			{
				DrawLeftTextFitted(spriteBatch, UI("Skills.NoPassive"), new Rectangle(panel.X + 30, passiveY, 400, 30), new Color(172, 180, 214), 0.74f);
			}

			DrawStatRowBackground(spriteBatch, pixel, new Rectangle(panel.X + 16, panel.Y + 492, StatsPanelContentWidth, 150));
			DrawLeftTextFitted(spriteBatch, UI("Skills.ActiveSlot"), new Rectangle(panel.X + 30, panel.Y + 504, 400, 28), Color.Gold, 0.86f);
			int activeY = panel.Y + 544;
			int activeIndex = 0;
			foreach (string skillId in leveledPlayer.UnlockedSkills)
			{
				if (!LeveledSkillRegistry.TryGet(skillId, out LeveledSkillDefinition skill) || skill.Type != LeveledSkillType.Active)
				{
					continue;
				}

				bool equipped = leveledPlayer.EquippedActiveSkill == skillId;
				Rectangle button = new(panel.X + 30, activeY + (activeIndex * 44), 400, 36);
				string cooldownText = skillId == "archmage.recharge" && leveledPlayer.ManaShieldRechargeCooldown > 0
					? UI("Common.Cooldown", leveledPlayer.ManaShieldRechargeCooldown / 60f)
					: string.Empty;
				if (skillId == "guardian.shield" && leveledPlayer.GuardianShieldCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.GuardianShieldCooldown / 60f);
				}
				else if (skillId == "blood_mage.stasis" && leveledPlayer.BloodStasisCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.BloodStasisCooldown / 60f);
				}
				else if (skillId == "berserker.blood_pact" && leveledPlayer.BerserkerBloodPactCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.BerserkerBloodPactCooldown / 60f);
				}
				else if (skillId == "shooting_star.dash" && leveledPlayer.ShootingStarDashCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.ShootingStarDashCooldown / 60f);
				}
				else if (skillId == "swarm_lord.hive_mind" && leveledPlayer.HiveMindCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.HiveMindCooldown / 60f);
				}
				else if (skillId == "punisher.punishment" && leveledPlayer.PunishmentCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.PunishmentCooldown / 60f);
				}
				else if (skillId == "marksman.evade" && leveledPlayer.MarksmanEvadeCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.MarksmanEvadeCooldown / 60f);
				}
				else if (skillId == "wraith.mana_infusion")
				{
					cooldownText = leveledPlayer.ManaInfusionTicks > 0
						? UI("Skills.HitsRemaining", leveledPlayer.ManaInfusionCharges)
						: leveledPlayer.ManaInfusionCooldown > 0
							? UI("Common.Cooldown", leveledPlayer.ManaInfusionCooldown / 60f)
							: string.Empty;
				}
				else if (skillId == "venomancer.venom_pulse" && leveledPlayer.VenomPulseCooldown > 0)
				{
					cooldownText = UI("Common.Cooldown", leveledPlayer.VenomPulseCooldown / 60f);
				}
				DrawButton(spriteBatch, pixel, button, $"{(equipped ? UI("Common.Equipped") : UI("Common.Equip"))} {skill.DisplayName}{cooldownText}", true);
				if (Main.mouseLeft && Main.mouseLeftRelease && button.Contains(Main.mouseX, Main.mouseY))
				{
					leveledPlayer.RequestEquipActiveSkill(equipped ? string.Empty : skillId);
				}
				if (button.Contains(Main.mouseX, Main.mouseY))
				{
					QueueTooltip(skill.Description);
				}
				activeIndex++;
			}

			if (activeIndex == 0)
			{
				DrawLeftTextFitted(spriteBatch, UI("Skills.NoActive"), new Rectangle(panel.X + 30, activeY, 400, 30), new Color(172, 180, 214), 0.74f);
			}
		}

		private void DrawSecondaryClassAdvancement(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle rectangle)
		{
			DrawStatRowBackground(spriteBatch, pixel, rectangle);
			if (leveledPlayer.SecondaryClass != LeveledSecondaryClass.None)
			{
				pendingSecondaryClass = LeveledSecondaryClass.None;
				DrawLeftTextFitted(spriteBatch, UI("Classes.Secondary.Current", GetSecondaryClassName(leveledPlayer.SecondaryClass)), new Rectangle(rectangle.X + 14, rectangle.Y + 12, rectangle.Width - 28, 28), Color.Gold, 0.88f);
				DrawLeftTextFitted(spriteBatch, GetSecondaryClassBonus(leveledPlayer.SecondaryClass), new Rectangle(rectangle.X + 14, rectangle.Y + 48, rectangle.Width - 28, 78), Color.White, 0.7f);
				return;
			}

			LeveledSecondaryClass[] choices = LeveledPlayer.GetSecondaryClasses(leveledPlayer.PrimaryClass);
			if (choices.Length == 0)
			{
				DrawLeftTextFitted(spriteBatch, UI("Classes.Secondary.NoneRegistered"), new Rectangle(rectangle.X + 14, rectangle.Y + 16, rectangle.Width - 28, 30), new Color(172, 180, 214), 0.74f);
				return;
			}

			bool canAdvance = leveledPlayer.CanAdvanceSecondaryClass;
			DrawLeftTextFitted(spriteBatch, canAdvance
				? UI("Classes.Secondary.Choose")
				: UI("Classes.Secondary.UnlocksAt", LeveledPlayer.SecondaryClassRequiredLevel),
				new Rectangle(rectangle.X + 14, rectangle.Y + 12, rectangle.Width - 28, 28), canAdvance ? Color.Gold : new Color(172, 180, 214), 0.8f);
			if (pendingSecondaryClass != LeveledSecondaryClass.None)
			{
				DrawLeftTextFitted(spriteBatch, UI("Messages.AdvanceConfirm", GetSecondaryClassName(pendingSecondaryClass)), new Rectangle(rectangle.X + 14, rectangle.Y + 48, rectangle.Width - 28, 24), Color.White, 0.7f);
				Rectangle confirm = new(rectangle.X + 104, rectangle.Y + 88, 96, 32);
				Rectangle cancel = new(rectangle.X + 228, rectangle.Y + 88, 96, 32);
				DrawButton(spriteBatch, pixel, confirm, UI("Common.Confirm"), true);
				DrawButton(spriteBatch, pixel, cancel, UI("Common.Cancel"), true);
				if (Main.mouseLeft && Main.mouseLeftRelease && confirm.Contains(Main.mouseX, Main.mouseY))
				{
					leveledPlayer.RequestAdvanceSecondaryClass(pendingSecondaryClass);
					pendingSecondaryClass = LeveledSecondaryClass.None;
				}
				else if (Main.mouseLeft && Main.mouseLeftRelease && cancel.Contains(Main.mouseX, Main.mouseY))
				{
					pendingSecondaryClass = LeveledSecondaryClass.None;
				}
				return;
			}

			for (int i = 0; i < choices.Length; i++)
			{
				int gap = 14;
				int buttonWidth = (rectangle.Width - 28 - gap) / 2;
				Rectangle button = new(rectangle.X + 14 + (i * (buttonWidth + gap)), rectangle.Y + 72, buttonWidth, 42);
				DrawButton(spriteBatch, pixel, button, GetSecondaryClassName(choices[i]), canAdvance);
				if (canAdvance && Main.mouseLeft && Main.mouseLeftRelease && button.Contains(Main.mouseX, Main.mouseY))
				{
					pendingSecondaryClass = choices[i];
				}
				if (button.Contains(Main.mouseX, Main.mouseY))
				{
					QueueTooltip(canAdvance ? GetSecondaryClassSummary(choices[i]) : UI("Messages.RequiresLevel", LeveledPlayer.SecondaryClassRequiredLevel));
				}
			}
		}

		private static string GetSecondaryClassSummary(LeveledSecondaryClass secondaryClass)
		{
			return UI($"Classes.Secondary.{secondaryClass}.Summary");
		}

		private static string GetSecondaryClassName(LeveledSecondaryClass secondaryClass)
		{
			return secondaryClass == LeveledSecondaryClass.None
				? UI("Common.None")
				: UI($"Classes.Secondary.{secondaryClass}.Name");
		}

		private static string GetSecondaryClassBonus(LeveledSecondaryClass secondaryClass)
		{
			return UI($"Classes.Secondary.{secondaryClass}.Bonus");
		}

		private void DrawPrimaryClassAdvancement(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle rectangle)
		{
			DrawStatRowBackground(spriteBatch, pixel, rectangle);

			if (leveledPlayer.PrimaryClass != LeveledPrimaryClass.None)
			{
				pendingPrimaryClass = LeveledPrimaryClass.None;
				DrawLeftTextFitted(spriteBatch, UI("Classes.Primary.Current", GetPrimaryClassName(leveledPlayer.PrimaryClass)), new Rectangle(rectangle.X + 14, rectangle.Y + 9, rectangle.Width - 28, 24), Color.Gold, 0.88f);
				DrawLeftTextFitted(spriteBatch, GetClassBonusLine(leveledPlayer.PrimaryClass, 0), new Rectangle(rectangle.X + 14, rectangle.Y + 36, rectangle.Width - 28, 20), Color.White, 0.68f);
				DrawLeftTextFitted(spriteBatch, GetClassBonusLine(leveledPlayer.PrimaryClass, 1), new Rectangle(rectangle.X + 14, rectangle.Y + 60, rectangle.Width - 28, 20), Color.White, 0.68f);
				return;
			}

			bool canAdvance = leveledPlayer.CanAdvancePrimaryClass;
			if (!canAdvance)
			{
				pendingPrimaryClass = LeveledPrimaryClass.None;
			}

			DrawLeftTextFitted(spriteBatch, canAdvance
				? UI("Classes.Primary.Choose")
				: UI("Classes.Primary.UnlocksAt", LeveledPlayer.PrimaryClassRequiredLevel),
				new Rectangle(rectangle.X + 14, rectangle.Y + 9, rectangle.Width - 28, 24), canAdvance ? Color.Gold : new Color(172, 180, 214), 0.78f);

			if (pendingPrimaryClass != LeveledPrimaryClass.None)
			{
				DrawPendingClassConfirmation(spriteBatch, pixel, leveledPlayer, rectangle);
				return;
			}

			int buttonWidth = 75;
			int gap = 7;
			int buttonY = rectangle.Y + 48;
			for (int i = 0; i < PrimaryClasses.Length; i++)
			{
				Rectangle button = new(rectangle.X + 14 + (i * (buttonWidth + gap)), buttonY, buttonWidth, 32);
				DrawButton(spriteBatch, pixel, button, GetPrimaryClassName(PrimaryClasses[i]), canAdvance);

				if (canAdvance && Main.mouseLeft && Main.mouseLeftRelease && button.Contains(Main.mouseX, Main.mouseY))
				{
					pendingPrimaryClass = PrimaryClasses[i];
				}

				if (button.Contains(Main.mouseX, Main.mouseY))
				{
					QueueTooltip(canAdvance
						? UI("Messages.AdvanceTo", GetPrimaryClassName(PrimaryClasses[i]))
						: UI("Messages.RequiresLevel", LeveledPlayer.PrimaryClassRequiredLevel));
				}
			}
		}

		private void DrawPendingClassConfirmation(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle rectangle)
		{
			Rectangle confirmButton = new(rectangle.X + 104, rectangle.Y + 48, 96, 32);
			Rectangle cancelButton = new(rectangle.X + 228, rectangle.Y + 48, 96, 32);
			DrawLeftTextFitted(spriteBatch, UI("Messages.AdvanceConfirm", GetPrimaryClassName(pendingPrimaryClass)), new Rectangle(rectangle.X + 14, rectangle.Y + 20, rectangle.Width - 28, 22), Color.White, 0.7f);
			DrawButton(spriteBatch, pixel, confirmButton, UI("Common.Confirm"), true);
			DrawButton(spriteBatch, pixel, cancelButton, UI("Common.Cancel"), true);

			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				if (confirmButton.Contains(Main.mouseX, Main.mouseY))
				{
					leveledPlayer.RequestAdvancePrimaryClass(pendingPrimaryClass);
					pendingPrimaryClass = LeveledPrimaryClass.None;
				}
				else if (cancelButton.Contains(Main.mouseX, Main.mouseY))
				{
					pendingPrimaryClass = LeveledPrimaryClass.None;
				}
			}

			if (confirmButton.Contains(Main.mouseX, Main.mouseY))
			{
				QueueTooltip(UI("Messages.ClassResetItem"));
			}
			else if (cancelButton.Contains(Main.mouseX, Main.mouseY))
			{
				QueueTooltip(UI("Messages.CancelAdvancement"));
			}
		}

		private void DrawStatRow(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, int statIndex, int x, int y)
		{
			int currentValue = GetStatValue(leveledPlayer, statIndex);
			int pendingValue = pendingStats[statIndex];
			Rectangle row = new(x, y, StatsPanelContentWidth, 40);
			Rectangle valueBox = new(x + 210, y + 5, 100, 30);
			Rectangle minusButton = new(x + 330, y + 5, 38, 30);
			Rectangle plusButton = new(x + 380, y + 5, 38, 30);
			bool canMinus = pendingValue > 0;
			bool canPlus = AvailablePendingPoints(leveledPlayer) > 0;

			DrawStatRowBackground(spriteBatch, pixel, row);
			DrawLeftTextFitted(spriteBatch, GetStatName(statIndex), new Rectangle(x + 14, y + 7, 180, 26), Color.White, 0.9f);
			DrawValueBox(spriteBatch, pixel, valueBox, $"{currentValue} + {pendingValue}");
			DrawButton(spriteBatch, pixel, minusButton, "-", canMinus);
			DrawButton(spriteBatch, pixel, plusButton, "+", canPlus);

			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				if (canMinus && minusButton.Contains(Main.mouseX, Main.mouseY))
				{
					pendingStats[statIndex]--;
				}
				else if (canPlus && plusButton.Contains(Main.mouseX, Main.mouseY))
				{
					pendingStats[statIndex]++;
				}
			}

			if (minusButton.Contains(Main.mouseX, Main.mouseY))
			{
				QueueTooltip(canMinus
					? $"{GetStatName(statIndex)} -1 ({GetStatDescription(leveledPlayer, statIndex)})"
					: UI("Messages.NoPendingPoint"));
			}
			else if (plusButton.Contains(Main.mouseX, Main.mouseY))
			{
				QueueTooltip(canPlus
					? $"{GetStatName(statIndex)} +1 ({GetStatDescription(leveledPlayer, statIndex)})"
					: UI("Messages.NoStatPoints"));
			}
		}

		private void QueueTooltip(string text)
		{
			hoverTooltipText = text;
		}

		private void DrawHoverTooltip(SpriteBatch spriteBatch, Texture2D pixel)
		{
			if (string.IsNullOrWhiteSpace(hoverTooltipText))
			{
				return;
			}

			const float scale = 0.8f;
			const int padding = 12;
			const int maxTextWidth = 400;
			List<string> lines = WrapTooltipText(hoverTooltipText, scale, maxTextWidth);
			float lineHeight = FontAssets.MouseText.Value.MeasureString("Ay").Y * scale + 2f;
			float textWidth = 0f;
			for (int i = 0; i < lines.Count; i++)
			{
				textWidth = Math.Max(textWidth, FontAssets.MouseText.Value.MeasureString(lines[i]).X * scale);
			}

			int width = (int)Math.Ceiling(textWidth) + (padding * 2);
			int height = (int)Math.Ceiling(lineHeight * lines.Count) + (padding * 2);
			int x = Main.mouseX + 18;
			int y = Main.mouseY + 18;
			x = Math.Clamp(x, 8, Math.Max(8, Main.screenWidth - width - 8));
			y = Math.Clamp(y, 8, Math.Max(8, Main.screenHeight - height - 8));

			Rectangle background = new(x, y, width, height);
			DrawRect(spriteBatch, pixel, background, new Color(12, 14, 22, 238));
			DrawBorder(spriteBatch, pixel, background, new Color(126, 108, 68, 235));
			DrawRect(spriteBatch, pixel, new Rectangle(background.X + 3, background.Y + 3, background.Width - 6, 1), new Color(226, 196, 112, 90));

			Vector2 position = new(background.X + padding, background.Y + padding);
			for (int i = 0; i < lines.Count; i++)
			{
				Utils.DrawBorderString(spriteBatch, lines[i], position + new Vector2(0f, lineHeight * i), Color.White, scale);
			}
		}

		private static List<string> WrapTooltipText(string text, float scale, float maxWidth)
		{
			List<string> lines = [];
			string[] paragraphs = text.Replace("\r", string.Empty).Split('\n');
			for (int paragraphIndex = 0; paragraphIndex < paragraphs.Length; paragraphIndex++)
			{
				string[] words = paragraphs[paragraphIndex].Split(' ', StringSplitOptions.RemoveEmptyEntries);
				if (words.Length == 0)
				{
					lines.Add(string.Empty);
					continue;
				}

				string currentLine = words[0];
				for (int wordIndex = 1; wordIndex < words.Length; wordIndex++)
				{
					string candidate = $"{currentLine} {words[wordIndex]}";
					if (FontAssets.MouseText.Value.MeasureString(candidate).X * scale <= maxWidth)
					{
						currentLine = candidate;
					}
					else
					{
						lines.Add(currentLine);
						currentLine = words[wordIndex];
					}
				}
				lines.Add(currentLine);
			}
			return lines;
		}

		private static void DrawBonusSummary(SpriteBatch spriteBatch, Texture2D pixel, LeveledPlayer leveledPlayer, Rectangle rectangle)
		{
			DrawStatRowBackground(spriteBatch, pixel, rectangle);
			DrawLeftTextFitted(spriteBatch, UI("BonusLabels.Current"), new Rectangle(rectangle.X + 14, rectangle.Y + 9, rectangle.Width - 28, 24), Color.Gold, 0.88f);

			int addedLife = leveledPlayer.MaxLife - LeveledPlayer.BaseMaxLife;
			int addedMana = leveledPlayer.Focus * 2;
			int addedDefense = LeveledPlayer.GetGuardDefenseBonus(leveledPlayer.Guard);
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Guardian)
			{
				int preGuardianDefense = (int)Math.Round(leveledPlayer.Player.statDefense / (double)(1f + LeveledPlayer.GuardianDefenseBonus));
				addedDefense += Math.Max(0, leveledPlayer.Player.statDefense - preGuardianDefense);
			}
			float addedDamage = GetDamageBonus(leveledPlayer) * 100f;
			float addedCritChance = GetCritChanceBonus(leveledPlayer);
			float addedManaPercent = LeveledPlayer.GetFocusManaPercentBonus(leveledPlayer.Focus) * 100f;
			float addedCritDamage = GetCritDamageBonus(leveledPlayer) * 100f;
			float addedMoveSpeed = GetMoveSpeedBonus(leveledPlayer) * 100f;
			float addedAttackSpeed = GetAttackSpeedBonus(leveledPlayer) * 100f;

			const int columnGap = 8;
			int columnWidth = (rectangle.Width - 28 - (columnGap * 2)) / 3;
			int column1 = rectangle.X + 14;
			int column2 = column1 + columnWidth + columnGap;
			int column3 = column2 + columnWidth + columnGap;
			DrawBonusLine(spriteBatch, UI("BonusLabels.Life"), $"+{addedLife}", column1, rectangle.Y + 38, columnWidth);
			DrawBonusLine(spriteBatch, GetDamageBonusLabel(leveledPlayer), FormatSignedPercent(addedDamage), column2, rectangle.Y + 38, columnWidth);
			DrawBonusLine(spriteBatch, UI("BonusLabels.Defense"), $"+{addedDefense}", column3, rectangle.Y + 38, columnWidth);
			DrawBonusLine(spriteBatch, UI("BonusLabels.Mana"), $"+{addedMana}, +{FormatPercent(addedManaPercent)}", column1, rectangle.Y + 72, columnWidth);
			DrawBonusLine(spriteBatch, GetCritBonusLabel(leveledPlayer), $"+{FormatPercent(addedCritChance)}", column2, rectangle.Y + 72, columnWidth);
			DrawBonusLine(spriteBatch, GetCritDamageBonusLabel(leveledPlayer), $"+{FormatPercent(addedCritDamage)}", column3, rectangle.Y + 72, columnWidth);
			DrawBonusLine(spriteBatch, UI("BonusLabels.Move"), $"+{FormatPercent(addedMoveSpeed)}", column1, rectangle.Y + 106, columnWidth);
			DrawBonusLine(spriteBatch, GetAttackSpeedBonusLabel(leveledPlayer), $"+{FormatPercent(addedAttackSpeed)}", column2, rectangle.Y + 106, columnWidth);
		}

		private static void DrawBonusLine(SpriteBatch spriteBatch, string label, string value, int x, int y, int width)
		{
			DrawLeftTextFitted(spriteBatch, label, new Rectangle(x, y, width, 18), new Color(172, 180, 214), 0.68f);
			DrawLeftTextFitted(spriteBatch, value, new Rectangle(x, y + 15, width, 20), Color.White, 0.74f);
		}

		private static string FormatPercent(float value)
		{
			return value % 1f == 0f ? $"{value:0}%" : $"{value:0.##}%";
		}

		private static string FormatSignedPercent(float value)
		{
			return value >= 0f ? $"+{FormatPercent(value)}" : FormatPercent(value);
		}

		private static string GetStatDescription(LeveledPlayer leveledPlayer, int statIndex)
		{
			bool hasClassSpecificDescription =
				(statIndex == 1 && leveledPlayer.PrimaryClass != LeveledPrimaryClass.None) ||
				((statIndex == 3 || statIndex == 4) &&
				 leveledPlayer.PrimaryClass is LeveledPrimaryClass.Warrior or LeveledPrimaryClass.Ranger or
					 LeveledPrimaryClass.Summoner or LeveledPrimaryClass.Rogue);
			if (hasClassSpecificDescription)
			{
				return UI($"Stats.{StatKeys[statIndex]}.{leveledPlayer.PrimaryClass}");
			}
			return UI($"Stats.{StatKeys[statIndex]}.Description");
		}

		private static string GetDamageBonusLabel(LeveledPlayer leveledPlayer)
		{
			return UI($"BonusLabels.Damage.{leveledPlayer.PrimaryClass}");
		}

		private static string GetCritBonusLabel(LeveledPlayer leveledPlayer)
		{
			return UI($"BonusLabels.Crit.{leveledPlayer.PrimaryClass}");
		}

		private static string GetCritDamageBonusLabel(LeveledPlayer leveledPlayer)
		{
			return UI($"BonusLabels.CritDamage.{leveledPlayer.PrimaryClass}");
		}

		private static string GetAttackSpeedBonusLabel(LeveledPlayer leveledPlayer)
		{
			return UI($"BonusLabels.AttackSpeed.{leveledPlayer.PrimaryClass}");
		}

		private static float GetMoveSpeedBonus(LeveledPlayer leveledPlayer)
		{
			float bonus = LeveledPlayer.GetAgilitySpeedBonus(leveledPlayer.Agility);
			if (leveledPlayer.PrimaryClass == LeveledPrimaryClass.Ranger)
			{
				bonus += LeveledPlayer.RangerMoveSpeedBonus;
			}
			else if (leveledPlayer.PrimaryClass == LeveledPrimaryClass.Summoner)
			{
				bonus += LeveledPlayer.SummonerMoveSpeedBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.SwarmLord)
			{
				bonus += LeveledPlayer.SwarmLordMoveSpeedBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Wraith)
			{
				bonus += LeveledPlayer.WraithMoveSpeedBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				bonus += LeveledPlayer.BerserkerBloodRageMaxMoveSpeedBonus * leveledPlayer.GetBerserkerBloodRagePercent();
			}

			return bonus;
		}

		private static float GetDamageBonus(LeveledPlayer leveledPlayer)
		{
			float bonus = LeveledPlayer.GetPowerDamageBonus(leveledPlayer.Power);
			if (leveledPlayer.PrimaryClass == LeveledPrimaryClass.Sorcerer)
			{
				bonus += leveledPlayer.GetSorcererMissingManaDamageBonus();
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Archmage)
			{
				bonus += leveledPlayer.GetArchmageMaxManaDamageBonus();
			}

			if (leveledPlayer.PrimaryClass == LeveledPrimaryClass.Ranger)
			{
				bonus += LeveledPlayer.RangerDamageBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Marksman && leveledPlayer.MarksmanEvadeBuffTicks > 0)
			{
				bonus += LeveledPlayer.MarksmanEvadeDamageBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.ShootingStar)
			{
				bonus = ((1f + bonus) * LeveledPlayer.ShootingStarDamageMultiplier) - 1f;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.SwarmLord)
			{
				bonus -= LeveledPlayer.SwarmLordSummonDamagePenalty;
				bonus += leveledPlayer.GetSwarmLordSlotDamageBonus();
				if (leveledPlayer.HiveMindTicks > 0)
				{
					bonus += LeveledPlayer.HiveMindSummonDamageBonus;
				}
			}
			else if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Punisher)
			{
				bonus += LeveledPlayer.PunisherSummonDamageBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				bonus += LeveledPlayer.BerserkerDamageBonus;
				bonus += LeveledPlayer.BerserkerBloodRageMaxDamageBonus * leveledPlayer.GetBerserkerBloodRagePercent();
				bonus += LeveledPlayer.BerserkerBloodPactMaxDamageBonus * leveledPlayer.BerserkerBloodPactPower;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Guardian)
			{
				bonus += LeveledPlayer.GuardianDamageMultiplier - 1f;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Venomancer)
			{
				bonus = ((1f + bonus) * LeveledPlayer.VenomancerDirectDamageMultiplier) - 1f;
			}

			return bonus;
		}

		private static float GetAttackSpeedBonus(LeveledPlayer leveledPlayer)
		{
			float bonus = LeveledPlayer.GetAgilitySpeedBonus(leveledPlayer.Agility);
			if (leveledPlayer.PrimaryClass == LeveledPrimaryClass.Ranger)
			{
				bonus += LeveledPlayer.RangerAttackSpeedBonus;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Berserker)
			{
				bonus += LeveledPlayer.BerserkerAttackSpeedBonus;
				bonus += LeveledPlayer.BerserkerBloodRageMaxAttackSpeedBonus * leveledPlayer.GetBerserkerBloodRagePercent();
				bonus += LeveledPlayer.BerserkerBloodPactMaxAttackSpeedBonus * leveledPlayer.BerserkerBloodPactPower;
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.ShootingStar)
			{
				bonus += LeveledPlayer.ShootingStarAttackSpeedBonus;
				float excessCritChance = Math.Max(0f, leveledPlayer.Player.GetTotalCritChance(DamageClass.Ranged) - 100f);
				bonus += Math.Min(LeveledPlayer.ShootingStarMaxExcessCritAttackSpeedBonus, excessCritChance * 0.01f);
			}
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Punisher)
			{
				bonus += LeveledPlayer.PunisherWhipAttackSpeedBonus;
			}

			return bonus;
		}

		private static float GetCritDamageBonus(LeveledPlayer leveledPlayer)
		{
			float bonus = LeveledPlayer.GetFocusCritDamageBonus(leveledPlayer.Focus);
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Marksman)
			{
				bonus += LeveledPlayer.MarksmanCritDamageBonus;
			}
			if (leveledPlayer.PrimaryClass == LeveledPrimaryClass.Rogue)
			{
				bonus += LeveledPlayer.RogueCritDamageBonus;
			}

			return bonus;
		}

		private static float GetCritChanceBonus(LeveledPlayer leveledPlayer)
		{
			float bonus = LeveledPlayer.GetFocusCritChanceBonus(leveledPlayer.Focus);
			if (leveledPlayer.SecondaryClass == LeveledSecondaryClass.Marksman)
			{
				bonus += LeveledPlayer.MarksmanCritChanceBonus;
			}

			return bonus;
		}

		private static string GetClassBonusLine(LeveledPrimaryClass primaryClass, int lineIndex)
		{
			return primaryClass == LeveledPrimaryClass.Summoner && lineIndex == 0
				? UI("Classes.Primary.Summoner.Bonus0", LeveledPlayer.SummonerMinionSlotBonus)
				: UI($"Classes.Primary.{primaryClass}.Bonus{lineIndex}");
		}

		private static string GetPrimaryClassName(LeveledPrimaryClass primaryClass)
		{
			return primaryClass == LeveledPrimaryClass.None
				? UI("Common.None")
				: UI($"Classes.Primary.{primaryClass}.Name");
		}

		private void HandleDragging(Rectangle panel, Rectangle dragHandle)
		{
			if (Main.mouseLeft && Main.mouseLeftRelease && dragHandle.Contains(Main.mouseX, Main.mouseY))
			{
				draggingStatsPanel = true;
				dragOffset = new Vector2(Main.mouseX - panel.X, Main.mouseY - panel.Y);
			}

			if (!Main.mouseLeft)
			{
				draggingStatsPanel = false;
			}

			if (draggingStatsPanel)
			{
				statsPanelPosition = new Vector2(Main.mouseX, Main.mouseY) - dragOffset;
				statsPanelPosition.X = MathHelper.Clamp(statsPanelPosition.X, 0f, Main.screenWidth - panel.Width);
				statsPanelPosition.Y = MathHelper.Clamp(statsPanelPosition.Y, 0f, Main.screenHeight - panel.Height);
			}
		}

		private static void DrawPanel(SpriteBatch spriteBatch, Texture2D pixel, Rectangle panel)
		{
			Texture2D frameTexture = TextureAssets.InventoryBack.Value;
			DrawSlicedTexture(spriteBatch, frameTexture, panel, Color.White * 0.96f, 10);

			Rectangle inner = new(panel.X + 10, panel.Y + 10, panel.Width - 20, panel.Height - 20);
			DrawRect(spriteBatch, pixel, inner, new Color(28, 31, 44, 232));
			DrawRect(spriteBatch, pixel, new Rectangle(inner.X, inner.Y, inner.Width, 42), new Color(62, 55, 86, 220));
			DrawRect(spriteBatch, pixel, new Rectangle(inner.X, inner.Y + 42, inner.Width, 2), new Color(210, 176, 92, 180));
			DrawBorder(spriteBatch, pixel, inner, new Color(10, 10, 14, 210));
		}

		private static void DrawButton(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, string text, bool enabled)
		{
			bool hovering = enabled && rectangle.Contains(Main.mouseX, Main.mouseY);
			Color fill = enabled
				? hovering ? new Color(72, 84, 148, 238) : new Color(54, 63, 116, 232)
				: new Color(42, 46, 65, 215);
			Color textColor = enabled ? Color.White : new Color(142, 148, 170);
			DrawPixelRoundedRect(spriteBatch, pixel, rectangle, new Color(20, 24, 48, 230));
			Rectangle inner = new(rectangle.X + 2, rectangle.Y + 2, rectangle.Width - 4, rectangle.Height - 5);
			DrawPixelRoundedRect(spriteBatch, pixel, inner, fill);
			DrawCenteredTextFitted(spriteBatch, text, new Rectangle(rectangle.X + 6, rectangle.Y + 4, rectangle.Width - 12, rectangle.Height - 8), textColor, 0.86f);
		}

		private static void DrawTabButton(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, string text, bool selected)
		{
			bool hovering = rectangle.Contains(Main.mouseX, Main.mouseY);
			Color fill = selected
				? new Color(70, 82, 148, 240)
				: hovering ? new Color(63, 74, 132, 238) : new Color(48, 56, 102, 230);
			DrawPixelRoundedRect(spriteBatch, pixel, rectangle, new Color(20, 24, 48, 230));
			Rectangle inner = new(rectangle.X + 2, rectangle.Y + 2, rectangle.Width - 4, rectangle.Height - 5);
			DrawPixelRoundedRect(spriteBatch, pixel, inner, fill);
			if (selected)
			{
				DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X + 10, rectangle.Bottom - 5, rectangle.Width - 20, 2), new Color(224, 192, 92, 230));
			}
			DrawCenteredTextFitted(spriteBatch, text, new Rectangle(rectangle.X + 6, rectangle.Y + 4, rectangle.Width - 12, rectangle.Height - 8), Color.White, 0.86f);
		}

		private static void DrawPixelRoundedRect(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, Color color)
		{
			if (rectangle.Width <= 4 || rectangle.Height <= 4)
			{
				DrawRect(spriteBatch, pixel, rectangle, color);
				return;
			}

			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X + 4, rectangle.Y, rectangle.Width - 8, rectangle.Height), color);
			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X, rectangle.Y + 4, rectangle.Width, rectangle.Height - 8), color);
			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X + 2, rectangle.Y + 2, rectangle.Width - 4, rectangle.Height - 4), color);
		}

		private static void DrawStatRowBackground(SpriteBatch spriteBatch, Texture2D pixel, Rectangle row)
		{
			Texture2D frameTexture = TextureAssets.InventoryBack.Value;
			DrawSlicedTexture(spriteBatch, frameTexture, row, Color.White * 0.76f, 8);
			DrawRect(spriteBatch, pixel, new Rectangle(row.X + 6, row.Y + 6, row.Width - 12, row.Height - 12), new Color(35, 38, 54, 212));
			DrawRect(spriteBatch, pixel, new Rectangle(row.X + 8, row.Y + 7, row.Width - 16, 1), Color.White * 0.18f);
		}

		private static void DrawValueBox(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, string text)
		{
			DrawRect(spriteBatch, pixel, rectangle, new Color(18, 20, 28, 220));
			DrawBorder(spriteBatch, pixel, rectangle, new Color(94, 84, 62, 210));
			DrawCenteredTextFitted(spriteBatch, text, rectangle, new Color(230, 220, 174), 0.84f);
		}

		private static void DrawResourceBar(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, int current, int max, Color fill, Color shine, string text)
		{
			max = Math.Max(1, max);
			current = Math.Clamp(current, 0, max);
			Texture2D frameTexture = TextureAssets.InventoryBack.Value;
			DrawSlicedTexture(spriteBatch, frameTexture, rectangle, Color.White * 0.92f, 8);

			Rectangle inner = new(rectangle.X + 6, rectangle.Y + 6, rectangle.Width - 12, rectangle.Height - 12);
			DrawRect(spriteBatch, pixel, inner, new Color(20, 22, 28, 220));

			int fillWidth = inner.Width * current / max;
			if (fillWidth > 0)
			{
				Rectangle fillRectangle = new(inner.X, inner.Y, fillWidth, inner.Height);
				DrawRect(spriteBatch, pixel, fillRectangle, fill);
				DrawRect(spriteBatch, pixel, new Rectangle(fillRectangle.X, fillRectangle.Y, fillRectangle.Width, Math.Max(1, fillRectangle.Height / 2)), shine * 0.45f);
				DrawRect(spriteBatch, pixel, new Rectangle(fillRectangle.Right - 1, fillRectangle.Y, 1, fillRectangle.Height), Color.White * 0.45f);
			}

			DrawBorder(spriteBatch, pixel, inner, new Color(8, 8, 10, 210));
			DrawCenteredTextFitted(spriteBatch, text, inner, Color.White, 0.86f);
		}

		private static void DrawExperienceBar(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, int level, int current, int max)
		{
			max = Math.Max(1, max);
			current = Math.Clamp(current, 0, max);
			int percent = current * 100 / max;
			Rectangle levelText = new(Math.Max(0, rectangle.X - 60), rectangle.Y + 2, 56, rectangle.Height - 4);
			DrawCenteredTextFitted(spriteBatch, UI("Common.LevelShort", level), levelText, Color.Gold, 0.86f);
			DrawResourceBar(spriteBatch, pixel, rectangle, current, max, new Color(132, 74, 203), new Color(204, 128, 255), $"{current}/{max} ({percent}%)");
		}

		private void HandleResourceBarDragging(Rectangle lifeBar, Rectangle manaBar, Rectangle experienceBar)
		{
			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				if (lifeBar.Contains(Main.mouseX, Main.mouseY))
				{
					StartResourceBarDrag(0, lifeBar);
				}
				else if (manaBar.Contains(Main.mouseX, Main.mouseY))
				{
					StartResourceBarDrag(1, manaBar);
				}
				else if (experienceBar.Contains(Main.mouseX, Main.mouseY))
				{
					StartResourceBarDrag(2, experienceBar);
				}
			}

			if (!Main.mouseLeft)
			{
				draggingResourceBar = -1;
			}

			if (draggingResourceBar == -1)
			{
				return;
			}

			Vector2 nextPosition = new(Main.mouseX, Main.mouseY);
			nextPosition -= dragOffset;
			LeveledClientConfig config = ModContent.GetInstance<LeveledClientConfig>();

			switch (draggingResourceBar)
			{
				case 0:
					SetResourceBarPosition(config, 0, ClampResourceBarPosition(nextPosition, lifeBar.Width, lifeBar.Height));
					break;
				case 1:
					SetResourceBarPosition(config, 1, ClampResourceBarPosition(nextPosition, manaBar.Width, manaBar.Height));
					break;
				case 2:
					SetResourceBarPosition(config, 2, ClampResourceBarPosition(nextPosition, experienceBar.Width, experienceBar.Height));
					break;
			}

			Main.LocalPlayer.mouseInterface = true;
		}

		private void StartResourceBarDrag(int barIndex, Rectangle bar)
		{
			draggingResourceBar = barIndex;
			dragOffset = new Vector2(Main.mouseX - bar.X, Main.mouseY - bar.Y);
			Main.LocalPlayer.mouseInterface = true;
		}

		private static Rectangle GetResourceBarRectangle(Vector2 position, int width, int height)
		{
			int x;
			if (position.X > 0f && position.X < 1f)
			{
				x = (int)((Main.screenWidth - width) * position.X);
			}
			else
			{
				x = position.X < 0f ? Main.screenWidth + (int)position.X : (int)position.X;
			}

			int y = position.Y < 0f ? Main.screenHeight + (int)position.Y : (int)position.Y;
			return new Rectangle(x, y, width, height);
		}

		private static Vector2 ClampResourceBarPosition(Vector2 position, int width, int height)
		{
			position.X = MathHelper.Clamp(position.X, 0f, Main.screenWidth - width);
			position.Y = MathHelper.Clamp(position.Y, 0f, Main.screenHeight - height);
			return position;
		}

		private static void SetResourceBarPosition(LeveledClientConfig config, int barIndex, Vector2 position)
		{
			switch (barIndex)
			{
				case 0:
					config.LifeBarX = position.X;
					config.LifeBarY = position.Y;
					break;
				case 1:
					config.ManaBarX = position.X;
					config.ManaBarY = position.Y;
					break;
				case 2:
					config.ExperienceBarX = position.X;
					config.ExperienceBarY = position.Y;
					break;
			}
		}

		private static void DrawRect(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, Color color)
		{
			spriteBatch.Draw(pixel, rectangle, color);
		}

		private static void DrawCircleOutline(SpriteBatch spriteBatch, Texture2D pixel, Vector2 center, float radius, Color color, float thickness, int segments)
		{
			float step = MathHelper.TwoPi / segments;
			int markerSize = Math.Max(1, (int)Math.Round(thickness));
			for (int i = 0; i < segments; i++)
			{
				float angle = step * i;
				Vector2 point = center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
				DrawRect(spriteBatch, pixel, new Rectangle(
					(int)Math.Round(point.X - markerSize / 2f),
					(int)Math.Round(point.Y - markerSize / 2f),
					markerSize,
					markerSize), color);
			}
		}

		private static void DrawBorder(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rectangle, Color color)
		{
			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 2), color);
			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X, rectangle.Bottom - 2, rectangle.Width, 2), color);
			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.X, rectangle.Y, 2, rectangle.Height), color);
			DrawRect(spriteBatch, pixel, new Rectangle(rectangle.Right - 2, rectangle.Y, 2, rectangle.Height), color);
		}

		private static void DrawSlicedTexture(SpriteBatch spriteBatch, Texture2D texture, Rectangle destination, Color color, int cornerSize)
		{
			int sourceCorner = Math.Min(cornerSize, Math.Min(texture.Width, texture.Height) / 2);
			int destCorner = Math.Min(cornerSize, Math.Min(destination.Width, destination.Height) / 2);
			int sourceMiddleWidth = texture.Width - (sourceCorner * 2);
			int sourceMiddleHeight = texture.Height - (sourceCorner * 2);
			int destMiddleWidth = destination.Width - (destCorner * 2);
			int destMiddleHeight = destination.Height - (destCorner * 2);

			Rectangle sourceTopLeft = new(0, 0, sourceCorner, sourceCorner);
			Rectangle sourceTop = new(sourceCorner, 0, sourceMiddleWidth, sourceCorner);
			Rectangle sourceTopRight = new(texture.Width - sourceCorner, 0, sourceCorner, sourceCorner);
			Rectangle sourceLeft = new(0, sourceCorner, sourceCorner, sourceMiddleHeight);
			Rectangle sourceMiddle = new(sourceCorner, sourceCorner, sourceMiddleWidth, sourceMiddleHeight);
			Rectangle sourceRight = new(texture.Width - sourceCorner, sourceCorner, sourceCorner, sourceMiddleHeight);
			Rectangle sourceBottomLeft = new(0, texture.Height - sourceCorner, sourceCorner, sourceCorner);
			Rectangle sourceBottom = new(sourceCorner, texture.Height - sourceCorner, sourceMiddleWidth, sourceCorner);
			Rectangle sourceBottomRight = new(texture.Width - sourceCorner, texture.Height - sourceCorner, sourceCorner, sourceCorner);

			spriteBatch.Draw(texture, new Rectangle(destination.X, destination.Y, destCorner, destCorner), sourceTopLeft, color);
			spriteBatch.Draw(texture, new Rectangle(destination.X + destCorner, destination.Y, destMiddleWidth, destCorner), sourceTop, color);
			spriteBatch.Draw(texture, new Rectangle(destination.Right - destCorner, destination.Y, destCorner, destCorner), sourceTopRight, color);
			spriteBatch.Draw(texture, new Rectangle(destination.X, destination.Y + destCorner, destCorner, destMiddleHeight), sourceLeft, color);
			spriteBatch.Draw(texture, new Rectangle(destination.X + destCorner, destination.Y + destCorner, destMiddleWidth, destMiddleHeight), sourceMiddle, color);
			spriteBatch.Draw(texture, new Rectangle(destination.Right - destCorner, destination.Y + destCorner, destCorner, destMiddleHeight), sourceRight, color);
			spriteBatch.Draw(texture, new Rectangle(destination.X, destination.Bottom - destCorner, destCorner, destCorner), sourceBottomLeft, color);
			spriteBatch.Draw(texture, new Rectangle(destination.X + destCorner, destination.Bottom - destCorner, destMiddleWidth, destCorner), sourceBottom, color);
			spriteBatch.Draw(texture, new Rectangle(destination.Right - destCorner, destination.Bottom - destCorner, destCorner, destCorner), sourceBottomRight, color);
		}

		private static void DrawText(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale)
		{
			Utils.DrawBorderString(spriteBatch, text, position, color, scale);
		}

		private static void DrawCenteredText(SpriteBatch spriteBatch, string text, Rectangle rectangle, Color color, float scale)
		{
			Vector2 size = FontAssets.MouseText.Value.MeasureString(text) * scale;
			Vector2 center = rectangle.Center.ToVector2();
			Utils.DrawBorderString(spriteBatch, text, center - (size / 2f) + new Vector2(0f, 2f), color, scale);
		}

		private static void DrawCenteredTextFitted(SpriteBatch spriteBatch, string text, Rectangle rectangle, Color color, float scale)
		{
			Vector2 measuredSize = FontAssets.MouseText.Value.MeasureString(text);
			float fittedScale = Math.Min(scale, Math.Min((rectangle.Width - 8f) / measuredSize.X, (rectangle.Height - 2f) / measuredSize.Y));
			fittedScale = Math.Max(0.01f, fittedScale);
			Vector2 size = measuredSize * fittedScale;
			Vector2 position = rectangle.Center.ToVector2() - (size / 2f) + new Vector2(0f, 2f);
			Utils.DrawBorderString(spriteBatch, text, position, color, fittedScale);
		}

		private static void DrawLeftTextFitted(SpriteBatch spriteBatch, string text, Rectangle rectangle, Color color, float scale)
		{
			Vector2 measuredSize = FontAssets.MouseText.Value.MeasureString(text);
			float fittedScale = Math.Min(scale, Math.Min((rectangle.Width - 4f) / measuredSize.X, (rectangle.Height - 2f) / measuredSize.Y));
			fittedScale = Math.Max(0.01f, fittedScale);
			Vector2 size = measuredSize * fittedScale;
			Vector2 position = new(rectangle.X, rectangle.Y + ((rectangle.Height - size.Y) / 2f) + 2f);
			Utils.DrawBorderString(spriteBatch, text, position, color, fittedScale);
		}

		private int AvailablePendingPoints(LeveledPlayer leveledPlayer)
		{
			return leveledPlayer.StatPoints - PendingTotal();
		}

		private int PendingTotal()
		{
			int total = 0;
			for (int i = 0; i < pendingStats.Length; i++)
			{
				total += pendingStats[i];
			}

			return total;
		}

		private void ClearPendingStats()
		{
			for (int i = 0; i < pendingStats.Length; i++)
			{
				pendingStats[i] = 0;
			}
		}

		private static int GetStatValue(LeveledPlayer leveledPlayer, int statIndex)
		{
			return statIndex switch
			{
				0 => leveledPlayer.Vitality,
				1 => leveledPlayer.Power,
				2 => leveledPlayer.Guard,
				3 => leveledPlayer.Focus,
				4 => leveledPlayer.Agility,
				_ => 0
			};
		}

		private static string GetStatName(int statIndex)
		{
			return UI($"Stats.{StatKeys[statIndex]}.Name");
		}

		private static string UI(string key, params object[] args)
		{
			return Language.GetTextValue($"Mods.LeveledReturn.UI.{key}", args);
		}
	}
}
