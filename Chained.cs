using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Chained;

public class Chained : Mod {
    public override void HandlePacket(BinaryReader reader, int whoAmI) {
        if (Main.netMode == NetmodeID.MultiplayerClient) {
            ModContent.GetInstance<ChainDrawing>().SyncWithServer(reader);
            return;
        }

        Player player = Main.player[whoAmI];

        player.position = reader.ReadVector2();
        player.velocity = reader.ReadVector2();
    }
}
