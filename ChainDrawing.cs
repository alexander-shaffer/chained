using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Chained;

public class ChainDrawing : ModSystem {
    private Asset<Texture2D> parallelLinkTexture = null;
    private Asset<Texture2D> orthogonalLinkTexture = null;
    private ClientLink[] links = [];

    public override void Load() {
        parallelLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/ParallelLink");
        orthogonalLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/OrthogonalLink");
    }

    public override void PostDrawTiles() {
        Main.spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
            null, Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0.0f) * Main.GameViewMatrix.TransformationMatrix);

        for (int i = 0; i < links.Length; i++) {
            links[i].Draw(parallelLinkTexture.Value, orthogonalLinkTexture.Value, i, links.Length);
        }

        Main.spriteBatch.End();
    }

    public override void PostUpdatePlayers() {
        foreach (Player player in Main.ActivePlayers) {
            if (player.whoAmI != Main.myPlayer) {
                player.gfxOffY = 0.0f;
            }
        }

        if (Main.netMode != NetmodeID.MultiplayerClient) {
            return;
        }

        foreach (ClientLink link in links) {
            link.UpdatePlayerPosition();
        }

        ModPacket packet = Mod.GetPacket();

        packet.WriteVector2(Main.LocalPlayer.position);
        packet.WriteVector2(Main.LocalPlayer.velocity);
    }

    public void SyncWithServer(BinaryReader reader) {
        bool isNewChain = reader.ReadBoolean();

        if (isNewChain) {
            bool isLoop = reader.ReadBoolean();
            links = new ClientLink[reader.ReadInt32()];

            for (int i = 0; i < links.Length; i++) {
                Link.Insert(links, new ClientLink(reader), i, isLoop);
            }

            return;
        }

        foreach (ClientLink link in links) {
            link.Sync(reader);
        }
    }
}
