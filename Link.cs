using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace Chained;

public class Link {
    protected const float WIDTH = 32.0f;

    protected Link Previous { get; private set; }
    protected Link Next { get; private set; }
    public bool IsParallel { get; init; }
    protected Player Player { get; init; }
    public Vector2 Position { get; protected set; }
    public float Rotation { get; protected set; }
    protected float Height { get => IsParallel ? 24.0f : 8.0f; }

    public static void Insert(Link[] links, Link current, int index, bool isLoop) {
        if (index > 0) {
            Link previous = links[index - 1];

            previous.Next = current;
            current.Previous = previous;
        }

        links[index] = current;

        if (isLoop && index == links.Length - 1) {
            Link next = links[0];

            current.Next = next;
            next.Previous = current;
        }
    }

    protected Vector2 AccelerationFrom(Link? link) {
        if (link == null) {
            return Vector2.Zero;
        }

        const float accelerationPerPixel = 0.2f;
        float acceleration = DistanceOverextended(link) * accelerationPerPixel;
        return (link.Position - Position).SafeNormalize(Vector2.Zero) * acceleration;
    }

    protected float DistanceOverextended(Link? link) {
        return link == null ? 0.0f : Math.Max(0.0f, Position.Distance(link.Position) - (WIDTH / 2.0f));
    }

    protected float OverextendedRatio() {
        const float maxDistanceOverextended = WIDTH * 0.35f;
        float greatestDistanceOverextended = Math.Max(DistanceOverextended(Previous), DistanceOverextended(Next));
        return Math.Min(greatestDistanceOverextended / maxDistanceOverextended, 1.0f);
    }
}
