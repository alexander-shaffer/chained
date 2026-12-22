using System.IO;
using Terraria.ModLoader;

namespace Chained;

public class Chained : Mod {
    public override void HandlePacket(BinaryReader reader, int whoAmI) {
        ModContent.GetInstance<ChainDrawing>().SyncWithServer(reader);
    }
}
