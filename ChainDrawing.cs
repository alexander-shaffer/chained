using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace Chained;

public class ChainDrawing : ModSystem {
    private Asset<Texture2D> parallelLinkTexture = null;
    private Asset<Texture2D> orthogonalLinkTexture = null;
    private Link[] links = [];

    public override void Load() {
        parallelLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/ParallelLink");
        orthogonalLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/OrthogonalLink");
    }

    public override void PostDrawTiles() {
        Main.spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
            null, Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0.0f) * Main.GameViewMatrix.TransformationMatrix);

        for (int i = 0; i < links.Length; i++) {
            bool isParallel = i % 2 == 0;
            float layerDepth = (isParallel ? i + 1.0f : i - 1.0f) / links.Length;
            Link previous = i == 0 ? null : links[i - 1];
            Link next = i == links.Length - 1 ? null : links[i + 1];

            links[i].Draw(isParallel ? parallelLinkTexture.Value : orthogonalLinkTexture.Value, previous, next, layerDepth);
        }

        Main.spriteBatch.End();
    }

    public void ResetLinks(int linkCount) {
        links = [.. Enumerable.Range(0, linkCount).Select(i => new Link(i % 2 == 0, new KinematicQuantities(Vector2.Zero)))];
    }

    public void UpdateLinks(BinaryReader reader) {
        foreach (Link link in links) {
            link.ReadFrom(reader);
        }
    }
}
