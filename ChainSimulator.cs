using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace Chained;

public class ChainSimulator : ModSystem {
    private Asset<Texture2D> parallelLinkTexture = null;
    private Asset<Texture2D> orthogonalLinkTexture = null;
    private Link[] links = null;
    private Link playerLink = null;
    private long startTime = 0;
    private int stepCount = 0;

    private void CreateChain(Vector2 startPosition, Vector2 endPosition) {
        const int count = 15;
        const float step = 1.0f / count;

        links = new Link[count];

        for (int i = 0; i < count; i++) {
            float t = i * step;
            float x = startPosition.X + ((endPosition.X - startPosition.X) * t);
            float y = startPosition.Y + ((endPosition.Y - startPosition.Y) * t);
            bool isParallel = i % 2 == 0;
            LinkTexture texture = new(isParallel ? parallelLinkTexture.Value : orthogonalLinkTexture.Value);

            KinematicQuantities kinematicQuantities = i == count - 1 ? new PlayerKinematicQuantities(Main.LocalPlayer) :
                new KinematicQuantities(new Vector2(x, y));

            links[i] = new Link(texture, kinematicQuantities);

            if (i == count - 1) {
                playerLink = links[i];
            }
        }
    }

    private void Step() {
        float greatestOverextendedRatio = 0.0f;

        for (int i = 1; i < links.Length; i++) {
            float overextendedRatio = links[i].StepVelocity(links[i - 1], i == links.Length - 1 ? null : links[i + 1]);
            greatestOverextendedRatio = Math.Max(greatestOverextendedRatio, overextendedRatio);
        }

        const float threshold = 0.5f;

        if (greatestOverextendedRatio > threshold) {
            Main.LocalPlayer.velocity += playerLink.Velocity * (greatestOverextendedRatio - threshold) / (1.0f - threshold);
        }

        for (int i = 1; i < links.Length; i++) {
            links[i].StepPosition(links[i - 1], i == links.Length - 1 ? null : links[i + 1]);
        }

        foreach (Link link in links) {
            link.ResolveCollisions();
        }

        stepCount++;
    }

    private void Simulate() {
        const float nanoSecondsPerSecond = 1e9f;
        const float stepsPerSecond = 240.0f;
        const float stepsPerNanosecond = stepsPerSecond / nanoSecondsPerSecond;
        int stepsToSimulate = (int) (Stopwatch.GetElapsedTime(startTime).TotalNanoseconds * stepsPerNanosecond) - stepCount;

        for (int i = 0; i < stepsToSimulate; i++) {
            Step();
        }
    }

    public override void Load() {
        parallelLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/ParallelLink");
        orthogonalLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/OrthogonalLink");
    }

    public override void OnWorldLoad() {
        Vector2 spawn = new Vector2(Main.spawnTileX, Main.spawnTileY).ToWorldCoordinates();
        CreateChain(spawn - new Vector2(0.0f, 240.0f), spawn);
        startTime = Stopwatch.GetTimestamp();
        stepCount = 0;
    }

    public override void PostDrawTiles() {
        Simulate();

        Main.spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
            null, Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0.0f) * Main.GameViewMatrix.TransformationMatrix);

        for (int i = 0; i < links.Length; i++) {
            bool isParallel = i % 2 == 0;
            float layerDepth = (isParallel ? i + 1.0f : i - 1.0f) / links.Length;
            Link previous = i == 0 ? null : links[i - 1];
            Link next = i == links.Length - 1 ? null : links[i + 1];

            links[i].Draw(previous, next, layerDepth);
        }

        Main.spriteBatch.End();
    }
}
