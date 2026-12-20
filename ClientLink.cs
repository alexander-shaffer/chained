using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace Chained;

public class ClientLink : Link {
    private const float MAX_DISTANCE_OVEREXTENDED = WIDTH * 0.35f;

    public ClientLink(BinaryReader reader) {
        IsParallel = reader.ReadBoolean();

        byte whoAmI = reader.ReadByte();

        if (whoAmI < Main.maxPlayers) {
            Player = Main.player[whoAmI];
        }

        Sync(reader);
    }

    public void Sync(BinaryReader reader) {
        Position = reader.ReadVector2();
        Rotation = reader.ReadSingle();
    }

    public void Draw(Texture2D parallelLinkTexture, Texture2D orthogonalLinkTexture, int index, int linkCount) {
        Rectangle bounds = new((int) Position.X, (int) Position.Y, (int) WIDTH, (int) Height);
        float overextendedRatio = OverextendedRatio();
        Color color = Lighting.GetColor(Position.ToTileCoordinates()).MultiplyRGB(new(1.0f, 1.0f - overextendedRatio, 1.0f - overextendedRatio));
        Texture2D texture = IsParallel ? parallelLinkTexture : orthogonalLinkTexture;
        Vector2 origin = new(texture.Width / 2.0f, texture.Height / 2.0f);
        float layerDepth = (IsParallel ? index + 1.0f : index - 1.0f) / linkCount;

        Main.spriteBatch.Draw(texture, bounds, null, color, Rotation, origin, SpriteEffects.None, layerDepth);
        const float threshold = 0.5f;

        // if (Player != null && Player.whoAmI == Main.myPlayer && overextendedRatio > threshold) {
        //     Vector2 acceleration = AccelerationFrom(previous) + AccelerationFrom(next);
        //     Player.velocity += acceleration * (overextendedRatio - threshold) / (1.0f - threshold);
        // }
    }

    public void UpdatePlayerPosition() {
        if (Player != null && Player.whoAmI != Main.myPlayer) {
            Player.position = Position - new Vector2(Player.width / 2.0f, Player.height / 2.0f);
        }
    }

    private float OverextendedRatio() {
        float greatestDistanceOverextended = Math.Max(DistanceOverextended(Previous), DistanceOverextended(Next));
        return Math.Min(greatestDistanceOverextended / MAX_DISTANCE_OVEREXTENDED, 1.0f);
    }
}
