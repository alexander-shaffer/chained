using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace Chained;

public class Link(KinematicQuantities kinematicQuantities) {
    private const float WIDTH = 32.0f;
    private const float MAX_DISTANCE_OVEREXTENDED = WIDTH * 0.35f;
    private readonly KinematicQuantities kinematicQuantities = kinematicQuantities;

    public Vector2 Velocity { get => kinematicQuantities.Velocity; private set => kinematicQuantities.Velocity = value; }

    public float StepVelocity(Link? previous, Link? next) {
        bool isPlayer = kinematicQuantities is PlayerKinematicQuantities;
        Vector2 netAcceleration = AccelerationFrom(previous) + AccelerationFrom(next);

        if (!isPlayer) {
            const float dragConstant = 0.07f;
            Vector2 dragAcceleration = Velocity * -dragConstant;
            Vector2 gravitationalAcceleration = new(0.0f, 0.08f);

            netAcceleration += dragAcceleration + gravitationalAcceleration;
        }

        Vector2 newVelocity = isPlayer ? netAcceleration : Velocity + netAcceleration;
        const float maxSpeed = 8.0f;

        Velocity = newVelocity.Length() > maxSpeed ? newVelocity.SafeNormalize(Vector2.Zero) * maxSpeed : newVelocity;
        return OverextendedRatio(previous, next);
    }

    public void StepPosition() {
        Position += Velocity;
    }

    public void Draw(Texture2D texture, Link? previous, Link? next, float layerDepth) {
        float height = texture.Height * (WIDTH / texture.Width);
        Rectangle bounds = new((int) Position.X, (int) Position.Y, (int) WIDTH, (int) height);
        float overextendedRatio = OverextendedRatio(previous, next);
        Color color = Lighting.GetColor(Position.ToTileCoordinates()).MultiplyRGB(new(1.0f, 1.0f - overextendedRatio, 1.0f - overextendedRatio));
        float rotation = 0;
        Vector2 origin = new(texture.Width / 2.0f, texture.Height / 2.0f);

        if (previous != null && next != null) {
            rotation = previous.Position.AngleTo(next.Position);
        }
        else if (previous != null || next != null) {
            rotation = Position.AngleTo(previous == null ? next.Position : previous.Position);
        }

        Main.spriteBatch.Draw(texture, bounds, null, color, rotation, origin, SpriteEffects.None, layerDepth);
    }

    private float DistanceOverextended(Link? link) {
        return link == null ? 0.0f : Math.Max(0.0f, Position.Distance(link.Position) - (WIDTH / 2.0f));
    }

    private float OverextendedRatio(Link? previous, Link? next) {
        float greatestDistanceOverextended = Math.Max(DistanceOverextended(previous), DistanceOverextended(next));
        return Math.Min(greatestDistanceOverextended / MAX_DISTANCE_OVEREXTENDED, 1.0f);
    }

    private Vector2 AccelerationFrom(Link? link) {
        if (link == null) {
            return Vector2.Zero;
        }

        const float accelerationPerPixel = 0.2f;
        float acceleration = DistanceOverextended(link) * accelerationPerPixel;
        return (link.Position - Position).SafeNormalize(Vector2.Zero) * acceleration;
    }

    private Vector2 Position { get => kinematicQuantities.Position; set => kinematicQuantities.Position = value; }
}
