
using UnityEngine;

public class Crosshair : MonoBehaviour
{
    [Header("References")]
    public Player player;

    [Header("Crosshair Settings")]
    public Color crosshairColor = Color.red;

    private Texture2D redDot;
    private Texture2D pistolCrosshair;

    private Player.WeaponType lastWeapon;

    // Cria as duas texturas de mira e aplica o cursor da arma inicial.
    void Start()
    {
        // Create cursor textures
        redDot = CreateCrosshair(false);
        pistolCrosshair = CreateCrosshair(true);

        // Set the initial cursor
        lastWeapon = player.currentWeapon;
        UpdateCursor();
    }

    // Verifica se a arma mudou antes de atualizar o cursor.
    void Update()
    {
        // Check if the selected weapon has changed
        if (lastWeapon != player.currentWeapon)
        {
            lastWeapon = player.currentWeapon;
            UpdateCursor();
        }
    }

    // Seleciona o cursor correspondente à arma equipada.
    void UpdateCursor()
    {
        // Change the cursor based on the selected weapon
        switch (player.currentWeapon)
        {
            case Player.WeaponType.Fist:

                Cursor.SetCursor(
                    null,
                    Vector2.zero,
                    CursorMode.Auto
                );

                break;

            case Player.WeaponType.Crowbar:

                Cursor.SetCursor(
                    redDot,
                    new Vector2(16, 16),
                    CursorMode.Auto
                );

                break;

            case Player.WeaponType.Pistol:

                Cursor.SetCursor(
                    pistolCrosshair,
                    new Vector2(16, 16),
                    CursorMode.Auto
                );

                break;
        }
    }

    // Desenha a mira pixel a pixel e inclui as linhas laterais quando solicitado.
    Texture2D CreateCrosshair(bool showLines)
    {
        // Create a transparent cursor texture
        Texture2D texture = new Texture2D(
            32,
            32,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        // Draw the crosshair pixel by pixel
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(16, 16)
                );

                bool centerDot = distance <= 2;

                bool circle = distance >= 9 &&
                              distance <= 10;

                bool horizontalLine =
                    y == 16 &&
                    Mathf.Abs(x - 16) >= 7;

                bool verticalLine =
                    x == 16 &&
                    Mathf.Abs(y - 16) >= 7;

                // Draw the dot and optional aiming lines
                bool drawPixel = centerDot ||
                    (showLines &&
                    (circle ||
                     horizontalLine ||
                     verticalLine));

                texture.SetPixel(
                    x,
                    y,
                    drawPixel
                        ? crosshairColor
                        : Color.clear
                );
            }
        }

        // Apply texture changes
        texture.Apply();

        return texture;
    }

    // Restaura o cursor padrão e libera as texturas criadas para a mira.
    void OnDestroy()
    {
        // Restore the default cursor
        Cursor.SetCursor(
            null,
            Vector2.zero,
            CursorMode.Auto
        );

        // Release generated textures
        Destroy(redDot);
        Destroy(pistolCrosshair);
    }
}
