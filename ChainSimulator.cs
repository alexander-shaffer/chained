using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Chained;

public class ChainSimulator {
    private readonly long simulationStartTime = Stopwatch.GetTimestamp();
    private int stepCount = 0;
    private Link[] links = [];

    public ChainSimulator(BinaryReader reader) {
        simulationStartTime = reader.ReadInt64();
        stepCount = reader.ReadInt32();
    }

    public ChainSimulator() { }

    public void WriteTo(ModPacket packet) {
        packet.Write(simulationStartTime);
        packet.Write(stepCount);
    }

    public void DeleteChain() {
        links = [];
    }

    public void ResetChain() {
        List<Player> players = [];

        foreach (Player player in Main.ActivePlayers) {
            players.Add(player);
        }

        const int minPlayerCount = 2;

        if (players.Count < minPlayerCount) {
            DeleteChain();
            return;
        }

        const int linksPerEdge = 15;
        bool isLoop = players.Count > minPlayerCount;
        int edgeCount = isLoop ? players.Count : 1;
        int linkIndex = 0;

        links = new Link[linksPerEdge * edgeCount];

        for (int playerIndex = 0; playerIndex < edgeCount; playerIndex++) {
            Player currentPlayer = players[playerIndex];
            Player nextPlayer = players[(playerIndex + 1) % players.Count];
            Vector2 edgeStart = currentPlayer.Center;
            Vector2 edgeEnd = nextPlayer.Center;

            for (int i = 0; i < linksPerEdge; i++) {
                bool isParallel = linkIndex % 2 == 0;
                bool isLinkCurrentPlayer = i == 0;
                bool isLinkNextPlayer = !isLoop && i == linksPerEdge - 1;
                Link link;

                if (isLinkCurrentPlayer || isLinkNextPlayer) {
                    Player player = isLinkCurrentPlayer ? currentPlayer : nextPlayer;
                    link = new Link(isParallel, player, player.Center);
                } else {
                    const float tStep = 1.0f / linksPerEdge;
                    float t = i * tStep;
                    Vector2 linkPosition = edgeStart + ((edgeEnd - edgeStart) * t);

                    link = new Link(isParallel, null, linkPosition);
                }

                Link.Insert(links, link, linkIndex, isLoop);
                linkIndex++;
            }
        }
    }

    public void Simulate() {
        const float nanoSecondsPerSecond = 1e9f;
        const float stepsPerSecond = 240.0f;
        const float stepsPerNanosecond = stepsPerSecond / nanoSecondsPerSecond;
        int stepsToSimulate = (int) ((Stopwatch.GetElapsedTime(simulationStartTime).TotalNanoseconds * stepsPerNanosecond) - stepCount);

        for (int i = 0; i < stepsToSimulate; i++) {
            Step();
        }
    }

    public void WriteSnapshotTo(ModPacket packet) {
        packet.Write(stepCount);
        packet.Write(links.Length);

        foreach (Link link in links) {
            link.WriteTo(packet);
        }
    }

    public void SyncWithSnapshot(BinaryReader reader) {
        stepCount = reader.ReadInt32();
        int snapshotLinkCount = reader.ReadInt32();

        for (int i = 0; i < snapshotLinkCount; i++) {
            Link.ReadFrom(reader, snapshotLinkCount == links.Length ? links[i] : null);
        }
    }

    public void Draw(Texture2D parallelLinkTexture, Texture2D orthogonalLinkTexture) {
        for (int i = 0; i < links.Length; i++) {
            links[i].Draw(parallelLinkTexture, orthogonalLinkTexture, i, links.Length);
        }
    }

    private void Step() {
        foreach (Link link in links) {
            link.StepVelocity();
        }

        foreach (Link link in links) {
            link.StepPosition();
        }

        foreach (Link link in links) {
            link.ResolveCollisions();
        }

        stepCount++;
    }
}
