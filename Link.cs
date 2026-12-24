using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Chained;

public class Link(bool isParallel, Player? player, Vector2 position) {
    private const float WIDTH = 32.0f;

    private readonly bool isParallel = isParallel;
    private readonly Player player = player;
    private Link previous = null;
    private Link next = null;

    private Vector2 position = position;

    private Vector2 velocity = Vector2.Zero;

    private float rotation = 0.0f;

    private float Height { get => isParallel ? 24.0f : 8.0f; }

    public static void Insert(Link[] links, Link current, int index, bool isLoop) {
        if (index > 0) {
            Link previous = links[index - 1];

            previous.next = current;
            current.previous = previous;
        }

        links[index] = current;

        if (isLoop && index == links.Length - 1) {
            Link next = links[0];

            current.next = next;
            next.previous = current;
        }
    }

    public static void ReadFrom(BinaryReader reader, Link? link) {
        Vector2 position = reader.ReadVector2();
        Vector2 velocity = reader.ReadVector2();

        link?.position = position;
        link?.velocity = velocity;
    }

    public void Draw(Texture2D parallelLinkTexture, Texture2D orthogonalLinkTexture, int index, int linkCount) {
        Rectangle bounds = new((int) position.X, (int) position.Y, (int) WIDTH, (int) Height);
        float overextendedRatio = OverextendedRatio();
        Color color = Lighting.GetColor(position.ToTileCoordinates()).MultiplyRGB(new(1.0f, 1.0f - overextendedRatio, 1.0f - overextendedRatio));
        Texture2D texture = isParallel ? parallelLinkTexture : orthogonalLinkTexture;
        Vector2 origin = new(texture.Width / 2.0f, texture.Height / 2.0f);
        float layerDepth = (isParallel ? index + 1.0f : index - 1.0f) / linkCount;

        Main.spriteBatch.Draw(texture, bounds, null, color, rotation, origin, SpriteEffects.None, layerDepth);
    }

    public void StepVelocity() {
        Vector2 acceleration = AccelerationFrom(previous) + AccelerationFrom(next);

        if (player != null) {
            float overextendedRatio = OverextendedRatio();
            const float threshold = 0.5f;

            acceleration *= (Math.Max(0.0f, overextendedRatio - threshold) / (1.0f - threshold));
        }

        const float dragConstant = 0.14f;
        Vector2 dragAcceleration = velocity * -dragConstant;
        Vector2 gravitationalAcceleration = player == null ? new(0.0f, 0.08f) : Vector2.Zero;

        acceleration += dragAcceleration + gravitationalAcceleration;

        Vector2 newVelocity = velocity + acceleration;
        const float maxSpeed = 4.0f;

        velocity = newVelocity.Length() > maxSpeed ? newVelocity.SafeNormalize(Vector2.Zero) * maxSpeed : newVelocity;
    }

    public void StepPosition() {
        if (player == null) {
            position += velocity;
        } else {
            player.position += Collision.AnyCollision(player.position, velocity, player.width, player.height);
            position = player.VisualPosition + new Vector2(player.width / 2.0f, player.height / 2.0f);
        }

        rotation = AngleBetween();
    }

    public void ResolveCollisions() {
        if (player != null) {
            return;
        }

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

    public void WriteTo(ModPacket packet) {
        packet.WriteVector2(position);
        packet.WriteVector2(velocity);
    }

    private float AngleBetween() {
        if (previous != null && next != null) {
            return previous.position.AngleTo(next.position);
        }

        if (previous != null || next != null) {
            return position.AngleTo(previous == null ? next.position : previous.position);
        }

        return 0;
    }

    private Vector2[] VerticesOfRectangle(Vector2 position, float width, float height) {
        return [position, new(position.X, position.Y + height), new(position.X + width, position.Y + height), new(position.X + width, position.Y)];
    }

    private (Vector2[] vertices, Vector2 min, Vector2 max) VerticesAndBoundingBox() {
        Vector2 topLeft = position - new Vector2(WIDTH / 2.0f, Height / 2.0f);
        Vector2[] vertices = VerticesOfRectangle(topLeft, WIDTH, Height);
        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);

        for (int i = 0; i < vertices.Length; i++) {
            Vector2 vertex = vertices[i] = vertices[i].RotatedBy(rotation, position);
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

        position += minTranslationVector;
    }

    private Vector2 AccelerationFrom(Link? link) {
        if (link == null) {
            return Vector2.Zero;
        }

        const float accelerationPerPixel = 0.2f;
        float acceleration = DistanceOverextended(link) * accelerationPerPixel;
        return (link.position - position).SafeNormalize(Vector2.Zero) * acceleration;
    }

    private float DistanceOverextended(Link? link) {
        return link == null ? 0.0f : Math.Max(0.0f, position.Distance(link.position) - (WIDTH / 2.0f));
    }

    private float OverextendedRatio() {
        const float maxDistanceOverextended = WIDTH * 0.35f;
        float greatestDistanceOverextended = Math.Max(DistanceOverextended(previous), DistanceOverextended(next));
        return Math.Min(greatestDistanceOverextended / maxDistanceOverextended, 1.0f);
    }
}
