using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Chained;

public class Link(bool isParallel, KinematicQuantities kinematicQuantities) {
    private const float WIDTH = 32.0f;
    private const float MAX_DISTANCE_OVEREXTENDED = WIDTH * 0.35f;
    private readonly KinematicQuantities kinematicQuantities = kinematicQuantities;
    private float rotation = 0.0f;

    public Vector2 Velocity { get => kinematicQuantities.Velocity; private set => kinematicQuantities.Velocity = value; }
    private Vector2 Position { get => kinematicQuantities.Position; set => kinematicQuantities.Position = value; }
    private float Height { get => isParallel ? 24.0f : 8.0f; }

    public void WriteTo(ModPacket packet) {
        packet.Write(rotation);
        packet.WriteVector2(Position);
    }

    public void ReadFrom(BinaryReader binaryReader) {
        rotation = binaryReader.ReadSingle();
        Position = binaryReader.ReadVector2();
    }

    public float StepVelocity(Link? previous, Link? next) {
        bool isPlayer = kinematicQuantities is PlayerKinematicQuantities;
        Vector2 netAcceleration = AccelerationFrom(previous) + AccelerationFrom(next);

        if (!isPlayer) {
            const float dragConstant = 0.14f;
            Vector2 dragAcceleration = Velocity * -dragConstant;
            Vector2 gravitationalAcceleration = new(0.0f, 0.08f);

            netAcceleration += dragAcceleration + gravitationalAcceleration;
        }

        Vector2 newVelocity = isPlayer ? netAcceleration : Velocity + netAcceleration;
        const float maxSpeed = 4.0f;

        Velocity = newVelocity.Length() > maxSpeed ? newVelocity.SafeNormalize(Vector2.Zero) * maxSpeed : newVelocity;
        return OverextendedRatio(previous, next);
    }

    public void StepPosition(Link? previous, Link? next) {
        Position += Velocity;
        rotation = AngleBetween(previous, next);
    }

    public void ResolveCollisions() {
        var (linkVertices, linkMin, linkMax) = VerticesAndBoundingBox();
        Point min = linkMin.ToTileCoordinates();
        Point max = linkMax.ToTileCoordinates();

        for (int x = min.X; x <= max.X; x++) {
            for (int y = min.Y; y <= max.Y; y++) {
                if (!Main.tile[x, y].HasTile) {
                    continue;
                }

                const float tileLength = 16.0f;
                Vector2[] tileVertices = VerticesOfRectangle(new Vector2(x * tileLength, y * tileLength), tileLength, tileLength);

                ApplySeparatingAxisTheorem(VerticesAndBoundingBox().vertices, tileVertices);
            }
        }
    }

    public void Draw(Texture2D texture, Link? previous, Link? next, float layerDepth) {
        Rectangle bounds = new((int) Position.X, (int) Position.Y, (int) WIDTH, (int) Height);
        float overextendedRatio = OverextendedRatio(previous, next);
        Color color = Lighting.GetColor(Position.ToTileCoordinates()).MultiplyRGB(new(1.0f, 1.0f - overextendedRatio, 1.0f - overextendedRatio));
        Vector2 origin = new(texture.Width / 2.0f, texture.Height / 2.0f);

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

    private float AngleBetween(Link? previous, Link? next) {
        if (previous != null && next != null) {
            return previous.Position.AngleTo(next.Position);
        }

        if (previous != null || next != null) {
            return Position.AngleTo(previous == null ? next.Position : previous.Position);
        }

        return 0;
    }

    private Vector2[] VerticesOfRectangle(Vector2 position, float width, float height) {
        return [position, new(position.X, position.Y + height), new(position.X + width, position.Y + height), new(position.X + width, position.Y)];
    }

    private (Vector2[] vertices, Vector2 min, Vector2 max) VerticesAndBoundingBox() {
        Vector2 topLeft = Position - new Vector2(WIDTH / 2.0f, Height / 2.0f);
        Vector2[] vertices = VerticesOfRectangle(topLeft, WIDTH, Height);
        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);

        for (int i = 0; i < vertices.Length; i++) {
            Vector2 vertex = vertices[i] = vertices[i].RotatedBy(rotation, Position);
            min = Vector2.Min(min, vertex);
            max = Vector2.Max(max, vertex);
        }

        return (vertices, min, max);
    }

    private Vector2 NormalOf(Vector2 vector1, Vector2 vector2) {
        Vector2 normal = Vector2.Normalize(vector2 - vector1);
        return new(-normal.Y, normal.X);
    }

    private Vector2[] NonParallelNormalsOfRectangle(Vector2[] rectangle) {
        return [NormalOf(rectangle[0], rectangle[1]), NormalOf(rectangle[1], rectangle[2])];
    }

    private (float min, float max) Project(Vector2[] vertices, Vector2 normal) {
        float min = float.MaxValue;
        float max = float.MinValue;

        foreach (Vector2 vertex in vertices) {
            float dot = Vector2.Dot(vertex, normal);

            min = Math.Min(min, dot);
            max = Math.Max(max, dot);
        }

        return (min, max);
    }

    private void ApplySeparatingAxisTheorem(Vector2[] linkVertices, Vector2[] tileVertices) {
        float smallestOverlap = float.MaxValue;
        Vector2 minTranslationVector = Vector2.Zero;

        foreach (Vector2 normal in NonParallelNormalsOfRectangle(linkVertices).Concat(NonParallelNormalsOfRectangle(tileVertices))) {
            var (linkMin, linkMax) = Project(linkVertices, normal);
            var (tileMin, tileMax) = Project(tileVertices, normal);
            bool noOverlap = linkMax < tileMin || tileMax < linkMin;

            if (noOverlap) {
                return;
            }

            float overlap = Math.Min(linkMax, tileMax) - Math.Max(linkMin, tileMin);

            if (overlap < smallestOverlap) {
                smallestOverlap = overlap;
                minTranslationVector = normal * overlap * (linkMin < tileMin ? -1 : 1);
            }
        }

        Position += minTranslationVector;
    }
}
