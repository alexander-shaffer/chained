using System;
using System.Collections.Generic;
using System.IO;
using Terraria.ModLoader;

namespace Chained;

public abstract class Message {
    private static readonly List<Message> messages = [];
    public static readonly NewChainMessage newChain = Register<NewChainMessage>();
    public static readonly UpdateLinksMessage updateLinks = Register<UpdateLinksMessage>();
    private static byte nextId = 0;

    private byte Id { get; init; } = 0;

    public static void IdentifyAndReceive(BinaryReader reader) {
        byte id = reader.ReadByte();

        if (id < messages.Count) {
            messages[id].Receive(reader);
            return;
        }

        ModContent.GetInstance<Chained>().Logger.Error($"Invalid message ID: {id}");
    }

    private static T Register<T>() where T : Message, new() {
        T message = new() { Id = nextId++ };

        messages.Add(message);
        return message;
    }

    public abstract void Receive(BinaryReader reader);

    protected ModPacket GetPacket() {
        ModPacket packet = ModContent.GetInstance<Chained>().GetPacket();

        packet.Write(Id);
        return packet;
    }
}
