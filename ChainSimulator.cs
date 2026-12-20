using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Chained;

public class ChainSimulator : ModSystem {
    private int playerCount = 0;
    private long lastClientSyncTime = 0;
    private ServerLink[] links = [];
    private bool isLoop = false;
    private long simulationStartTime = 0;
    private int stepCount = 0;

    public override void PostUpdatePlayers() {
        if (Main.netMode != NetmodeID.Server) {
            return;
        }

        List<Player> players = [];

        foreach (Player player in Main.ActivePlayers) {
            players.Add(player);
        }

        if (players.Count != playerCount) {
            playerCount = players.Count;
            CreateChain(players);

            const bool isNewChain = true;
            SyncClients(isNewChain);

            simulationStartTime = Stopwatch.GetTimestamp();
            stepCount = 0;
        }

        Simulate();

        const double secondsPerNotification = 1.0 / 20.0;

        if (Stopwatch.GetElapsedTime(lastClientSyncTime).TotalSeconds > secondsPerNotification) {
            SyncClients();
            lastClientSyncTime = Stopwatch.GetTimestamp();
        }
    }

    private void CreateChain(List<Player> players) {
        const int minPlayerCount = 2;
        isLoop = playerCount > minPlayerCount;

        if (playerCount < minPlayerCount) {
            links = [];
            return;
        }

        const int linksPerEdge = 15;
        int edgeCount = isLoop ? playerCount : 1;
        int linkIndex = 0;

        links = new ServerLink[linksPerEdge * edgeCount];

        for (int playerIndex = 0; playerIndex < edgeCount; playerIndex++) {
            Player currentPlayer = players[playerIndex];
            Player nextPlayer = players[(playerIndex + 1) % playerCount];
            Vector2 edgeStart = currentPlayer.Center;
            Vector2 edgeEnd = nextPlayer.Center;

            for (int i = 0; i < linksPerEdge; i++) {
                bool isParallel = linkIndex % 2 == 0;
                bool isLinkCurrentPlayer = i == 0;
                bool isLinkNextPlayer = !isLoop && i == linksPerEdge - 1;
                ServerLink link;

                if (isLinkCurrentPlayer || isLinkNextPlayer) {
                    Player player = isLinkCurrentPlayer ? currentPlayer : nextPlayer;
                    link = new ServerLink(isParallel, player, player.Center);
                } else {
                    const float tStep = 1.0f / linksPerEdge;
                    float t = i * tStep;
                    Vector2 linkPosition = edgeStart + ((edgeEnd - edgeStart) * t);

                    link = new ServerLink(isParallel, null, linkPosition);
                }

                Link.Insert(links, link, linkIndex, isLoop);
                linkIndex++;
            }
        }
    }

    private void SyncClients(bool isNewChain = false) {
        ModPacket packet = Mod.GetPacket();

        packet.Write(isNewChain);

        if (isNewChain) {
            packet.Write(isLoop);
            packet.Write(links.Length);
        }

        foreach (ServerLink link in links) {
            if (isNewChain) {
                link.WriteAsNewClientLink(packet);
            } else {
                link.WriteAsExistingClientLink(packet);
            }
        }

        packet.Send();
    }

    private void Step() {
        foreach (ServerLink link in links) {
            link.StepVelocity();
        }

        foreach (ServerLink link in links) {
            link.StepPosition();
        }

        foreach (ServerLink link in links) {
            link.ResolveCollisions();
        }

        stepCount++;
    }

    private void Simulate() {
        const float nanoSecondsPerSecond = 1e9f;
        const float stepsPerSecond = 240.0f;
        const float stepsPerNanosecond = stepsPerSecond / nanoSecondsPerSecond;
        int stepsToSimulate = (int) (Stopwatch.GetElapsedTime(simulationStartTime).TotalNanoseconds * stepsPerNanosecond) - stepCount;

        for (int i = 0; i < stepsToSimulate; i++) {
            Step();
        }
    }
}
