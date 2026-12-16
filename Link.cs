using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace Chained;

public class Link(Vector2 position) {
    private const float WIDTH = 32.0f;
    private Vector2 position = position;
    private Vector2 velocity = Vector2.Zero;

    public void StepVelocity(Link? previous, Link? next) {
        const float dragConstant = 0.004f;
        Vector2 dragAcceleration = velocity * -dragConstant;
        Vector2 gravitationalAcceleration = new(0.0f, 0.0085f);
        Vector2 netAcceleration = AccelerationFrom(previous) + AccelerationFrom(next) + dragAcceleration + gravitationalAcceleration;
        Vector2 newVelocity = velocity + netAcceleration;
        const float maxSpeed = 8.0f;

        velocity = newVelocity.Length() > maxSpeed ? newVelocity.SafeNormalize(Vector2.Zero) * maxSpeed : newVelocity;
    }

    public void StepPosition() {
        position += velocity;
    }

    public void Draw(Texture2D texture, Link next, float layerDepth) {
        float height = texture.Height * (WIDTH / texture.Width);
        Rectangle bounds = new((int) position.X, (int) position.Y, (int) WIDTH, (int) height);
        Color color = Lighting.GetColor(position.ToTileCoordinates());
        float rotation = position.AngleTo(next.position);
        Vector2 origin = new(texture.Width / 3.0f, texture.Height / 2.0f);

        Main.spriteBatch.Draw(texture, bounds, null, color, rotation, origin, SpriteEffects.None, layerDepth);
    }

    private Vector2 AccelerationFrom(Link? link) {
        if (link == null) {
            return Vector2.Zero;
        }

        const float activationDistance = WIDTH / 2.0f;
        float pixelsPastActivationDistance = Math.Max(0.0f, position.Distance(link.position) - activationDistance);
        const float accelerationPerPixel = 0.05f;
        float acceleration = pixelsPastActivationDistance * accelerationPerPixel;
        return (link.position - position).SafeNormalize(Vector2.Zero) * acceleration;
    }
}
