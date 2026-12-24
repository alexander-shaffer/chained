using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Chained;

public class ChainedModSystem : ModSystem {
    private enum MessageToClient : byte {
        InitializeChainSimulator,
        SyncChain,
    }

    private class ChainedMod : Mod {
        public override void HandlePacket(BinaryReader reader, int whoAmI) => ModContent.GetInstance<ChainedModSystem>().HandlePacket(reader);
    }

    private class ChainedPlayer : ModPlayer {
        public override void PlayerConnect() => ModContent.GetInstance<ChainedModSystem>().OnPlayerCountChanged(Player.whoAmI);
        public override void PlayerDisconnect() => ModContent.GetInstance<ChainedModSystem>().OnPlayerCountChanged();
    }

    private readonly Stopwatch syncChainTimer = Stopwatch.StartNew();
    private Asset<Texture2D> parallelLinkTexture = null;
    private Asset<Texture2D> orthogonalLinkTexture = null;
    private Stopwatch playerCountChangedTimer = null;
    private ChainSimulator chainSimulator = null;

    public override void Load() {
        parallelLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/ParallelLink");
        orthogonalLinkTexture = Mod.Assets.Request<Texture2D>("Assets/Textures/OrthogonalLink");
    }

    public override void OnWorldLoad() {
        if (Main.netMode == NetmodeID.Server) {
            chainSimulator = new ChainSimulator();
        }
    }

    public override void OnWorldUnload() {
        playerCountChangedTimer = null;
        chainSimulator = null;
    }

    public override void PostUpdatePlayers() {
        if (chainSimulator == null) {
            return;
        }

        if (playerCountChangedTimer?.ElapsedMilliseconds > 3000) {
            playerCountChangedTimer = null;
            chainSimulator.ResetChain();
        }

        chainSimulator.Simulate();

        const long millisecondsPerClientSync = 50;

        if (Main.netMode == NetmodeID.Server && syncChainTimer.ElapsedMilliseconds > millisecondsPerClientSync) {
            syncChainTimer.Restart();
            ModPacket packet = Mod.GetPacket();

            packet.Write((byte) MessageToClient.SyncChain);
            chainSimulator.WriteSnapshotTo(packet);
            packet.Send();
        }
    }

    public override void PostDrawTiles() {
        Main.spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
            null, Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0.0f) * Main.GameViewMatrix.TransformationMatrix);

        chainSimulator?.Draw(parallelLinkTexture.Value, orthogonalLinkTexture.Value);
        Main.spriteBatch.End();
    }

    private void HandlePacket(BinaryReader reader) {
        MessageToClient messageType = (MessageToClient) reader.ReadByte();

        switch (messageType) {
            case MessageToClient.InitializeChainSimulator:
                chainSimulator = new ChainSimulator(reader);
                break;
            case MessageToClient.SyncChain:
                chainSimulator?.SyncWithSnapshot(reader);
                break;
        }
    }

    private void OnPlayerCountChanged(int connectingPlayer = -1) {
        playerCountChangedTimer = Stopwatch.StartNew();
        chainSimulator?.DeleteChain();

        if (connectingPlayer > -1 && Main.netMode == NetmodeID.Server) {
            if (chainSimulator == null) {
                throw new InvalidOperationException("The ChainSimulator must be initialized on the server before the clients");
            }

            ModPacket packet = Mod.GetPacket();

            packet.Write((byte) MessageToClient.InitializeChainSimulator);
            chainSimulator.WriteTo(packet);
            packet.Send(connectingPlayer);
        }
    }
}
