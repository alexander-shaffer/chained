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
		On_MessageBuffer.GetData += OnGetData;
	}

    public override void Unload() {
		On_MessageBuffer.GetData -= OnGetData;
    }

    private void OnGetData(On_MessageBuffer.orig_GetData orig, MessageBuffer self, int start, int length, out int messageType) {
		Player player = null;
		Vector2 originalPosition = Vector2.Zero;
		Vector2 originalVelocity = Vector2.Zero;

		if (Main.netMode == NetmodeID.Server) {
			player = Main.player[self.whoAmI];
			originalPosition = player.position;
			originalVelocity = player.velocity;
		}

		orig(self, start, length, out messageType);

        if (Main.netMode == NetmodeID.Server && messageType == MessageID.PlayerControls) {
			player.position = originalPosition;
			player.velocity = originalVelocity;
		}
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
        if (Main.netMode != NetmodeID.MultiplayerClient) {
            return;
        }

        foreach (ClientLink link in links) {
            link.UpdatePlayerPosition();
        }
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
