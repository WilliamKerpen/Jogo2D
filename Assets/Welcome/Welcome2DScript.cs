using UnityEngine;

namespace Unity.U2D.Welcome
{
    [CreateAssetMenu(fileName = "Welcome2DScript", menuName = "Welcome/Welcome2DScript")]
    class Welcome2DScript : ScriptableObject
    {
        // Abre no navegador a página da Unity sobre desenvolvimento de jogos em 2D.
        public static void Open2DLandingPage()
        {
            Application.OpenURL("https://unity.com/features/2d");
        }
    }
}
