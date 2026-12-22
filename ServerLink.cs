using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Chained;

public class ServerLink : Link {
    public Vector2 Velocity { get; private set; } = Vector2.Zero;

    public ServerLink(bool isParallel, Player? player, Vector2 position) {
        IsParallel = isParallel;
        Player = player;
        Position = position;
    }

    public void StepVelocity() {
        const float dragConstant = 0.14f;
        Vector2 dragAcceleration = Velocity * -dragConstant;
        Vector2 gravitationalAcceleration = Player == null ? new(0.0f, 0.08f) : Vector2.Zero;
        Vector2 netAcceleration = AccelerationFrom(Previous) + AccelerationFrom(Next) + dragAcceleration + gravitationalAcceleration;
        Vector2 newVelocity = Velocity + netAcceleration;
        const float maxSpeed = 4.0f;

        Velocity = newVelocity.Length() > maxSpeed ? newVelocity.SafeNormalize(Vector2.Zero) * maxSpeed : newVelocity;

        if (Player == null) {
            return;
        }

        float overextendedRatio = OverextendedRatio();
        const float threshold = 0.5f;

        if (overextendedRatio > threshold) {
            Player.velocity += Velocity * (overextendedRatio - threshold) / (1.0f - threshold);
        }
    }

    public void StepPosition() {
        Player?.gfxOffY = 0.0f;
        Position = Player == null ? Position + Velocity : Player.VisualPosition + new Vector2(Player.width / 2.0f, Player.height / 2.0f);
        Rotation = AngleBetween();
    }

    public void ResolveCollisions() {
        if (Player != null) {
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

    public void WriteAsNewClientLink(ModPacket packet) {
        packet.Write(IsParallel);
        packet.Write((byte) (Player == null ? Main.maxPlayers : Player.whoAmI));
        WriteAsExistingClientLink(packet);
    }

    public void WriteAsExistingClientLink(ModPacket packet) {
        packet.WriteVector2(Position);
        packet.Write(Rotation);
    }

    private float AngleBetween() {
        if (Previous != null && Next != null) {
            return Previous.Position.AngleTo(Next.Position);
        }

        if (Previous != null || Next != null) {
            return Position.AngleTo(Previous == null ? Next.Position : Previous.Position);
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
            Vector2 vertex = vertices[i] = vertices[i].RotatedBy(Rotation, Position);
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
