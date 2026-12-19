using System.IO;
using Terraria.ModLoader;

namespace Chained;

public class NewChainMessage : Message {
    public void Send(int linkCount) {
        ModPacket packet = GetPacket();

        packet.Write(linkCount);
        packet.Send();
    }

    public override void Receive(BinaryReader reader) {
        int linkCount = reader.ReadInt32();
        ModContent.GetInstance<ChainDrawing>().ResetLinks(linkCount);
    }
}
