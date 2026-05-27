using UnityEngine;

public static class RuntimeSpriteFactory
{
    private static Sprite whiteSquare;

    public static Sprite WhiteSquare
    {
        get
        {
            if (whiteSquare == null)
            {
                Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                texture.name = "Runtime White Square";
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                texture.hideFlags = HideFlags.HideAndDontSave;

                whiteSquare = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    1f);

                whiteSquare.name = "Runtime White Square";
                whiteSquare.hideFlags = HideFlags.HideAndDontSave;
            }

            return whiteSquare;
        }
    }
}
