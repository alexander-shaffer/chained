using Microsoft.Xna.Framework;

namespace Chained;

public class KinematicQuantities(Vector2 position) {
    public virtual Vector2 Position { get; set; } = position;
    public Vector2 Velocity { get; set; }
}
