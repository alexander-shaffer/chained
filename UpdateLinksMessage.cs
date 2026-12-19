using System.IO;
using Terraria.ModLoader;

namespace Chained;

public class UpdateLinksMessage : Message {
    public void Send(Link[] links) {
        ModPacket packet = GetPacket();

        foreach (Link link in links) {
            link.WriteTo(packet);
        }

        packet.Send();
    }

    public override void Receive(BinaryReader reader) {
        ModContent.GetInstance<ChainDrawing>().UpdateLinks(reader);
    }
}
