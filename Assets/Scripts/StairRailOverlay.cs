using UnityEngine;

public sealed class StairRailOverlay : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] stairs;

    // Pixel coordinates on ESCADA SEM PISO, measured from the top left.
    // The handrail and posts cover the actors while the treads render below them.
    private static readonly Vector4[] Posts =
    {
        new Vector4(54, 735, 109, 983),
        new Vector4(144, 675, 184, 809),
        new Vector4(241, 610, 281, 749),
        new Vector4(337, 545, 378, 691),
        new Vector4(434, 480, 475, 627),
        new Vector4(530, 415, 571, 567),
        new Vector4(627, 350, 669, 505),
        new Vector4(724, 285, 765, 445),
        new Vector4(820, 220, 862, 385),
        new Vector4(916, 155, 960, 325),
        new Vector4(1013, 90, 1055, 265),
        new Vector4(1093, 59, 1150, 291)
    };

    private Sprite rail;
    private Texture2D railTexture;

    // Recorta o corrimão e seus postes da imagem da escada para desenhá-los à frente dos personagens.
    private void Awake()
    {
        var source = stairs[0].sprite;
        var rect = source.rect;
        int width = (int)rect.width;
        int height = (int)rect.height;
        var sourcePixels = source.texture.GetPixels((int)rect.x, (int)rect.y, width, height);
        var railPixels = new Color[width * height];

        CopyStrip(49, 102, 705, 705, 740, 740);
        CopyStrip(87, 1106, 707, 25, 748, 69);
        CopyStrip(1092, 1157, 31, 31, 70, 70);
        foreach (var post in Posts)
            CopyStrip((int)post.x, (int)post.z, post.y, post.y, post.w, post.w);

        railTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = source.texture.filterMode,
            wrapMode = TextureWrapMode.Clamp
        };
        railTexture.SetPixels(railPixels);
        railTexture.Apply(false, true);

        var pivot = new Vector2(source.pivot.x / width, source.pivot.y / height);
        rail = Sprite.Create(railTexture, new Rect(0, 0, width, height), pivot,
            source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        rail.name = "Corrimão";

        foreach (var stair in stairs)
        {
            var overlay = new GameObject("Corrimão").AddComponent<SpriteRenderer>();
            overlay.gameObject.layer = stair.gameObject.layer;
            overlay.transform.SetParent(stair.transform, false);
            overlay.sprite = rail;
            overlay.sharedMaterial = stair.sharedMaterial;
            overlay.color = stair.color;
            overlay.sortingLayerID = stair.sortingLayerID;
            overlay.sortingOrder = 2;
        }

        // Copia os pixels entre as bordas superior e inferior de uma faixa inclinada.
        void CopyStrip(int left, int right, float topLeft, float topRight, float bottomLeft, float bottomRight)
        {
            for (int x = left; x < Mathf.Min(right, width); x++)
            {
                float t = Mathf.InverseLerp(left, right, x);
                int top = Mathf.FloorToInt(Mathf.Lerp(topLeft, topRight, t));
                int bottom = Mathf.Min(height, Mathf.CeilToInt(Mathf.Lerp(bottomLeft, bottomRight, t)));
                for (int y = top; y < bottom; y++)
                {
                    int index = x + (height - 1 - y) * width;
                    railPixels[index] = sourcePixels[index];
                }
            }
        }
    }

    // Libera o sprite e a textura gerados para o corrimão.
    private void OnDestroy()
    {
        Destroy(rail);
        Destroy(railTexture);
    }
}
