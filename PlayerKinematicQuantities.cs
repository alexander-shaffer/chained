using Microsoft.Xna.Framework;
using Terraria;

namespace Chained;

public class PlayerKinematicQuantities(Player player) : KinematicQuantities(player.Center) {
    private readonly Player player = player;

    public override Vector2 Position { get => player.Center; set { } }
    public override Vector2 Velocity { get => player.velocity; set => player.velocity = value; }
}
