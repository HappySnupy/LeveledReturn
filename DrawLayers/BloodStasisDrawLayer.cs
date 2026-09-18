using System;
using LeveledReturn.ModPlayers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace LeveledReturn.DrawLayers
{
	public sealed class BloodStasisDrawLayer : PlayerDrawLayer
	{
		public override Position GetDefaultPosition()
		{
			return PlayerDrawLayers.AfterLastVanillaLayer;
		}

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			return drawInfo.shadow == 0f &&
				drawInfo.drawPlayer.GetModPlayer<LeveledPlayer>().IsBloodStasisActive;
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			Player player = drawInfo.drawPlayer;
			Vector2 center = drawInfo.Position +
				new Vector2(player.width * 0.5f, player.height * 0.5f + player.gfxOffY) -
				Main.screenPosition;
			float radius = 34f + MathF.Sin(Main.GlobalTimeWrappedHourly * 5f) * 1.5f;
			float innerRadius = radius - 2.5f;
			Texture2D pixel = TextureAssets.MagicPixel.Value;
			Color borderColor = new Color(210, 18, 48) * 0.72f;
			Color fillColor = new Color(120, 0, 28) * 0.24f;
			int verticalRadius = (int)MathF.Ceiling(radius);

			for (int y = -verticalRadius; y <= verticalRadius; y++)
			{
				float outerRatio = y / radius;
				if (MathF.Abs(outerRatio) > 1f)
				{
					continue;
				}

				float outerHalfWidth = radius * MathF.Sqrt(1f - (outerRatio * outerRatio));
				AddSlice(ref drawInfo, pixel, center, y, outerHalfWidth, borderColor);

				if (MathF.Abs(y) < innerRadius)
				{
					float innerRatio = y / innerRadius;
					float innerHalfWidth = innerRadius * MathF.Sqrt(1f - (innerRatio * innerRatio));
					AddSlice(ref drawInfo, pixel, center, y, innerHalfWidth, fillColor);
				}
			}
		}

		private static void AddSlice(ref PlayerDrawSet drawInfo, Texture2D pixel, Vector2 center, int y, float halfWidth, Color color)
		{
			int width = Math.Max(1, (int)MathF.Ceiling(halfWidth * 2f));
			Rectangle destination = new(
				(int)MathF.Round(center.X - (width * 0.5f)),
				(int)MathF.Round(center.Y + y),
				width,
				1);
			DrawData data = new DrawData(
				pixel,
				destination,
				null,
				color,
				0f,
				Vector2.Zero,
				SpriteEffects.None,
				0);
			drawInfo.DrawDataCache.Add(data);
		}
	}
}
