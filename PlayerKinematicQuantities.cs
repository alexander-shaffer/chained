using Microsoft.Xna.Framework;
using Terraria;

namespace Chained;

public class PlayerKinematicQuantities(Player player) : KinematicQuantities(VisualCenter(player)) {
    private static Vector2 VisualCenter(Player player) {
        return player.VisualPosition + new Vector2(player.width / 2.0f, player.height / 2.0f);
    }

    private readonly Player player = player;

    public override Vector2 Position { get => VisualCenter(player); set { } }
    public override Vector2 Velocity { get => player.velocity; set => player.velocity = value; }
}
