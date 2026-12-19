using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Chained;

public class ChainSimulator : ModSystem {
    private int previousPlayerCount = 0;
    private long lastClientNotificationTime = 0;
    private Link[] links = [];
    private Link[] playerLinks = [];
    private long simulationStartTime = 0;
    private int stepCount = 0;

    public override void PreUpdateWorld() {
        if (Main.netMode != NetmodeID.Server) {
            return;
        }

        int playerCount = 0;

        foreach (Player _ in Main.ActivePlayers) {
            playerCount++;
        }

        if (playerCount != previousPlayerCount) {
            CreateChain(playerCount);
            previousPlayerCount = playerCount;
        }

        Simulate();

        const double secondsPerNotification = 1.0 / 20.0;

        if (Stopwatch.GetElapsedTime(lastClientNotificationTime).TotalSeconds > secondsPerNotification) {
            Message.updateLinks.Send(links);
            lastClientNotificationTime = Stopwatch.GetTimestamp();
        }
    }

    private void CreateChain(int playerCount) {
        const int minPlayerCount = 2;

        if (playerCount < minPlayerCount) {
            return;
        }

        const int linksPerEdge = 15;
        bool hasMinPlayers = playerCount == minPlayerCount;
        int edgeCount = hasMinPlayers ? 1 : playerCount;
        int linkCount = linksPerEdge * edgeCount;
        int linkIndex = 0;

        links = new Link[linkCount];
        playerLinks = new Link[playerCount];

        for (int playerIndex = 0; playerIndex < edgeCount; playerIndex++) {
            Player currentPlayer = Main.player[playerIndex];
            Player nextPlayer = Main.player[(playerIndex + 1) % playerCount];
            Vector2 edgeStart = currentPlayer.Center;
            Vector2 edgeEnd = nextPlayer.Center;

            for (int i = 0; i < linksPerEdge; i++) {
                bool isParallel = linkIndex % 2 == 0;
                bool isLinkCurrentPlayer = i == 0;
                bool isLinkNextPlayer = hasMinPlayers && i == linksPerEdge - 1;

                if (isLinkCurrentPlayer || isLinkNextPlayer) {
                    PlayerKinematicQuantities kinematicQuantities = new(isLinkCurrentPlayer ? currentPlayer : nextPlayer);
                    playerLinks[playerIndex + isLinkNextPlayer.ToInt()] = links[linkIndex] = new Link(isParallel, kinematicQuantities);
                }
                else {
                    const float tStep = 1.0f / linksPerEdge;
                    float t = i * tStep;
                    Vector2 linkPosition = edgeStart + ((edgeEnd - edgeStart) * t);

                    links[linkIndex] = new Link(isParallel, new KinematicQuantities(linkPosition));
                }

                linkIndex++;
            }
        }

        simulationStartTime = Stopwatch.GetTimestamp();
        stepCount = 0;
        Message.newChain.Send(linkCount);
    }

    private void Step() {
        float greatestOverextendedRatio = 0.0f;

        for (int i = 1; i < links.Length; i++) {
            float overextendedRatio = links[i].StepVelocity(links[i - 1], i == links.Length - 1 ? null : links[i + 1]);
            greatestOverextendedRatio = Math.Max(greatestOverextendedRatio, overextendedRatio);
        }

        const float threshold = 0.5f;

        if (greatestOverextendedRatio > threshold) {
            for (int i = 0; i < playerLinks.Length; i++) {
                Main.player[i].velocity += playerLinks[i].Velocity * (greatestOverextendedRatio - threshold) / (1.0f - threshold);
            }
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
        int stepsToSimulate = (int) (Stopwatch.GetElapsedTime(simulationStartTime).TotalNanoseconds * stepsPerNanosecond) - stepCount;

        for (int i = 0; i < stepsToSimulate; i++) {
            Step();
        }
    }
}
