using UnityEngine;

namespace MimicsDayOut
{
    public sealed class PantryHud : MonoBehaviour
    {
        public PantryGame game;
        GUIStyle type;
        static readonly Color Navy = new Color32(17,30,49,246);
        static readonly Color Gold = new Color32(255,210,96,255);
        static readonly Color Mint = new Color32(102,228,222,255);

        void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Label(Rect area, string text, Color color, int size)
        {
            type.fontSize = size;
            type.normal.textColor = color;
            GUI.Label(area, text, type);
        }

        bool Button(Rect area, string text)
        {
            Fill(area, area.Contains(Event.current.mousePosition) ? Mint : Gold);
            Label(area, text, Navy, 20);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        void OnGUI()
        {
            type ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale, x = w * .5f;
            Fill(new Rect(0,0,w,56), Navy);
            Label(new Rect(14,0,260,56), "01    /    KITCHEN PANTRY", Mint, 19);
            Label(new Rect(x-180,0,360,56), $"CHEESE   {game.Held} / 2     •     {new[]{"LIGHT","LOADED","STUFFED"}[game.Held]}", Gold, 20);
            Label(new Rect(w-284,0,270,56), $"HP  4/4     •     COINS  {game.Score/10}/3     +{game.Score}", Color.white, 17);
            Fill(new Rect(0,h-46,w,46), Navy);
            Label(new Rect(0,h-46,w,46), "WASD   Move       SPACE   Jump       E   Bite       HOLD Q   Aim       R   Retry       ESC   Pause", Color.white, 17);
            Fill(new Rect(x-277,h-94,554,42), Navy);
            Label(new Rect(x-277,h-94,554,42), game.Hint, Mint, 18);
            if (!game.Paused && !game.Won) return;
            Fill(new Rect(0,0,w,h), new Color(.03f,.06f,.12f,.58f));
            float y = h*.5f - 146;
            Fill(new Rect(x-245,y,490,292), Navy);
            Fill(new Rect(x-245,y,490,5), Gold);
            Label(new Rect(x-245,y+20,490,60), game.Won ? "Pantry escaped!" : "Paused", Gold, 36);
            Label(new Rect(x-245,y+82,490,35), $"Score  {game.Score}/30     •     Time  {game.Timer:F1}s", Color.white, 21);
            string best = game.NewBest ? "New personal best!" : $"Best time   {PlayerPrefs.GetFloat(PantryGame.BestKey):F1}s";
            Label(new Rect(x-245,y+116,490,35), game.Won ? best : "Bring both cheeses to the chimney", Mint, 17);
            if (Button(new Rect(x-174,y+168,348,43), game.Won ? "Play again" : "Resume"))
            {
                if (game.Won) game.Restart(); else game.Pause();
            }
            if (Button(new Rect(x-174,y+223,348,43), "Quit"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
