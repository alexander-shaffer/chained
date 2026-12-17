using Microsoft.Xna.Framework.Graphics;

namespace Chained;

public class LinkTexture(Texture2D texture) {
    public const float SCALED_WIDTH = 32.0f;

    public static implicit operator Texture2D(LinkTexture scaledTexture) => scaledTexture.texture;

    public readonly Texture2D texture = texture;
    public readonly float scaledHeight = texture.Height * (SCALED_WIDTH / texture.Width);

    public float Width { get => texture.Width; }
    public float Height { get => texture.Height; }
}
