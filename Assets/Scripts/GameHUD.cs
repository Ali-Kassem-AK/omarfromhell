using System.Collections.Generic;
using UnityEngine;

namespace OmarFromHell
{
    // Draws all menus, Egyptian Arabic HUD panels, item silhouettes, exit sign, and hover cursor.
    public class GameHUD : MonoBehaviour
    {
        private static Font arabicFont;

        // Loads and caches the Almarai-Bold Arabic font from Resources (with Tahoma fallback).
        public static Font GetArabicFont()
        {
            if (arabicFont == null)
                arabicFont = Resources.Load<Font>("Fonts/Almarai-Bold") ?? Font.CreateDynamicFontFromOSFont("Tahoma", 18);
            return arabicFont;
        }

        // Unity 6 IMGUI (TextCore ATG) natively runs HarfBuzz shaping + ICU BiDi.
        // Only wrap raw logical Arabic in RLE/PDF so mixed numbers, colons, and brackets stay RTL.
        public static string Ar(string text) => string.IsNullOrEmpty(text) ? text : "\u202B" + text + "\u202C";

        private string toastText;
        private float toastTimer;
        private Texture2D darkBg;
        private Texture2D rowBg;
        private Texture2D goldAccent;
        private Texture2D silhouetteBg;
        private Texture2D silhouetteDoneBg;
        private Texture2D yellowCursor;
        private Texture2D blueCursor;
        private bool cursorIsBlue;
        private readonly Dictionary<string, Texture> itemIcons = new Dictionary<string, Texture>();

        // Creates UI background textures, procedural yellow/blue cursors, and loads the 5 item silhouette icons.
        private void Awake()
        {
            darkBg = MakeTex(new Color(0.10f, 0.14f, 0.22f, 0.92f));
            rowBg = MakeTex(new Color(0.15f, 0.20f, 0.30f, 0.88f));
            goldAccent = MakeTex(new Color(0.95f, 0.75f, 0.20f, 1f));
            silhouetteBg = MakeTex(new Color(0.88f, 0.90f, 0.94f, 1f));
            silhouetteDoneBg = MakeTex(new Color(0.18f, 0.72f, 0.38f, 1f));
            yellowCursor = BuildCursorTexture(new Color(1f, 0.82f, 0.20f), new Color(1f, 0.96f, 0.65f));
            blueCursor = BuildCursorTexture(new Color(0.22f, 0.72f, 1f), new Color(0.70f, 0.93f, 1f));
            Cursor.SetCursor(yellowCursor, new Vector2(2f, 2f), CursorMode.Auto);

            foreach (var img in FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include))
                if (img.sprite != null && img.sprite.name.StartsWith("Silhouette_"))
                    itemIcons[img.sprite.name] = img.sprite.texture;
        }

        // Displays a temporary notification banner at the top center of the screen.
        public void ShowToast(string message, float duration = 3f)
        {
            toastText = message;
            toastTimer = duration;
        }

        // Counts down the toast timer and updates the hover cursor every frame.
        private void Update()
        {
            if (toastTimer > 0f) toastTimer -= Time.unscaledDeltaTime;
            UpdateHoverCursor();
        }

        // Raycasts under the mouse and switches the cursor from yellow to blue over interactive objects.
        private void UpdateHoverCursor()
        {
            if (Camera.main == null) return;
            bool overInteractive = false;
            foreach (var hit in Physics.RaycastAll(Camera.main.ScreenPointToRay(Input.mousePosition), 80f))
            {
                if (hit.collider.gameObject.layer == 2) continue;
                if (hit.collider.GetComponentInParent<InteractableItem>() != null ||
                    hit.collider.GetComponentInParent<PrankSpot>() != null ||
                    hit.collider.GetComponentInParent<HidingWardrobe>() != null ||
                    hit.collider.GetComponentInParent<FloorPortal>() != null ||
                    hit.collider.GetComponentInParent<EscapeExitDoor>() != null)
                {
                    overInteractive = true;
                    break;
                }
            }
            if (overInteractive != cursorIsBlue)
            {
                cursorIsBlue = overInteractive;
                Cursor.SetCursor(cursorIsBlue ? blueCursor : yellowCursor, new Vector2(2f, 2f), CursorMode.Auto);
            }
        }

        // Renders either the active menu scene or the full gameplay HUD, toasts, and pause/game-over popups.
        private void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.isMenuScene) { DrawMenuScene(gm); return; }

            DrawExitDoorSign(gm);
            DrawTopStatsBar(gm);
            DrawItemSilhouettes(gm);
            DrawPrankTasksPanel(gm);
            DrawCarryingBar(gm);

            if (toastTimer > 0f && !string.IsNullOrEmpty(toastText))
                DrawToastBanner(toastText);

            if (gm.isPaused)
                DrawModal("اللعبة واقفة", "كمل اللعب", gm.TogglePause, "القائمة الرئيسية", () => gm.LoadScene("MainMenu"));
            else if (gm.isGameOver)
                DrawModal(gm.isVictory ? $"كسبت يا بطل! النقاط: {gm.score}" : "خلصت اللعبة", "العب تاني", gm.RestartLevel, "القائمة الرئيسية", () => gm.LoadScene("MainMenu"));
        }

        // Draws the Main Menu, Level Selection, and 3D Character Inspection UI screens.
        private void DrawMenuScene(GameManager gm)
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            float cx = (Screen.width - 320) * 0.5f;
            var btn = ArButton(16);

            if (scene == "CharacterInspection")
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, 54), darkBg);
                GUI.Label(new Rect(0, 8, Screen.width, 38), Ar("معاينة الشخصيات 3D"), BoldLabel(22, new Color(1f, 0.8f, 0.25f), TextAnchor.MiddleCenter));
                if (GUI.Button(new Rect(18, 10, 165, 34), Ar("القائمة الرئيسية"), ArButton(14))) gm.LoadScene("MainMenu");
                return;
            }

            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkBg);
            if (scene == "LevelSelection")
            {
                GUI.Label(new Rect(0, 90, Screen.width, 50), Ar("اختار المرحلة"), BoldLabel(34, new Color(1f, 0.78f, 0.2f), TextAnchor.MiddleCenter));
                if (GUI.Button(new Rect(cx, 180, 320, 56), Ar("بيت عمر فرج المصري"), btn)) gm.LoadScene("OmarFaragHouse");
                if (GUI.Button(new Rect(cx, 256, 320, 44), Ar("ارجع للقائمة الرئيسية"), ArButton(14))) gm.LoadScene("MainMenu");
                return;
            }

            GUI.Label(new Rect(0, 80, Screen.width, 56), Ar("عمر من جهنم"), BoldLabel(40, new Color(1f, 0.78f, 0.2f), TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0, 134, Screen.width, 30), Ar("بيت عمر فرج المصري"), BoldLabel(16, Color.white, TextAnchor.MiddleCenter));
            if (GUI.Button(new Rect(cx, 195, 320, 46), Ar("ابدأ اللعب"), btn)) gm.LoadScene("OmarFaragHouse");
            if (GUI.Button(new Rect(cx, 253, 320, 46), Ar("اختار المرحلة"), btn)) gm.LoadScene("LevelSelection");
            if (GUI.Button(new Rect(cx, 311, 320, 46), Ar("شوف الشخصيات"), btn)) gm.LoadScene("CharacterInspection");
            if (GUI.Button(new Rect(cx, 369, 320, 46), Ar("اطلع من اللعبة"), btn)) Application.Quit();
        }

        // Projects the Dining Room exit door's world position to screen space and draws its Arabic sign.
        private void DrawExitDoorSign(GameManager gm)
        {
            var door = gm.ExitDoor;
            if (door == null || string.IsNullOrEmpty(door.SignLabel) || Camera.main == null) return;
            Vector3 sp = Camera.main.WorldToScreenPoint(door.SignWorldPos);
            if (sp.z <= 0f) return;
            Rect r = new Rect(sp.x - 66f, Screen.height - sp.y - 14f, 132f, 28f);
            GUI.DrawTexture(r, darkBg);
            Color col = door.isUnlocked ? new Color(0.25f, 0.96f, 0.50f) : new Color(1f, 0.35f, 0.30f);
            GUI.Label(r, Ar(door.SignLabel), BoldLabel(13, col, TextAnchor.MiddleCenter));
        }

        // Draws the top HUD bar showing score, countdown timer, lives, prank count, and current room.
        private void DrawTopStatsBar(GameManager gm)
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, 44), darkBg);
            GUI.DrawTexture(new Rect(0, 42, Screen.width, 2), goldAccent);
            var style = BoldLabel(16, Color.white, TextAnchor.MiddleCenter);
            int mins = Mathf.FloorToInt(gm.timeRemaining / 60f);
            int secs = Mathf.FloorToInt(gm.timeRemaining % 60f);
            string room = gm.Player != null ? GameManager.GetRoomName(gm.Player.transform.position) : "البيت";

            GUI.Label(new Rect(15, 4, 160, 36), Ar($"النقاط: {gm.score}"), BoldLabel(16, new Color(1f, 0.78f, 0.2f), TextAnchor.MiddleLeft));
            GUI.Label(new Rect(Screen.width * 0.25f, 4, 160, 36), Ar($"الوقت: {mins:00}:{secs:00}"), style);
            GUI.Label(new Rect(Screen.width * 0.44f, 4, 140, 36), Ar($"المحاولات: {gm.lives}"), BoldLabel(16, new Color(1f, 0.35f, 0.35f), TextAnchor.MiddleCenter));
            GUI.Label(new Rect(Screen.width * 0.60f, 4, 160, 36), Ar($"المقالب: {gm.pranksCompleted}/{gm.totalPranks}"), BoldLabel(16, new Color(0.3f, 0.9f, 0.5f), TextAnchor.MiddleCenter));
            GUI.Label(new Rect(Screen.width - 275, 4, 260, 36), Ar($"الأوضة: {room}"), BoldLabel(14, new Color(0.55f, 0.82f, 1f), TextAnchor.MiddleRight));
        }

        // Draws the top-left panel with the 5 prank item silhouettes (turning green when collected).
        private void DrawItemSilhouettes(GameManager gm)
        {
            Rect box = new Rect(14, 54, 290, 76);
            GUI.DrawTexture(box, darkBg);
            GUI.DrawTexture(new Rect(box.x, box.y, box.width, 2), goldAccent);
            GUI.Label(new Rect(22, 57, 274, 20), Ar("أدوات المقالب"), BoldLabel(12, new Color(1f, 0.8f, 0.25f), TextAnchor.MiddleRight));

            var spots = gm.Pranks?.Spots;
            if (spots == null) return;

            for (int i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                bool collected = spot.isArmed || spot.isCompleted || (gm.Player != null && gm.Player.HasItem(spot.spec.requiredItem));
                Rect slot = new Rect(22 + i * 54, 81, 46, 42);
                GUI.DrawTexture(slot, collected ? silhouetteDoneBg : silhouetteBg);
                string key = "Silhouette_" + spot.spec.requiredItem.Replace(' ', '_');
                if (itemIcons.TryGetValue(key, out var icon) && icon != null)
                {
                    GUI.color = collected ? Color.white : new Color(0.20f, 0.24f, 0.30f, 1f);
                    GUI.DrawTexture(new Rect(slot.x + 4, slot.y + 4, slot.width - 8, slot.height - 8), icon, ScaleMode.ScaleToFit);
                    GUI.color = Color.white;
                }
                else
                {
                    var slotStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = collected ? Color.white : Color.black } };
                    GUI.Label(slot, collected ? "✓" : (i + 1).ToString(), slotStyle);
                }
            }
        }

        // Draws the top-right checklist of all 5 prank tasks with room labels and armed/done status.
        private void DrawPrankTasksPanel(GameManager gm)
        {
            var spots = gm.Pranks?.Spots;
            if (spots == null) return;

            float w = 265f;
            float h = 38f + spots.Count * 42f;
            Rect panel = new Rect(Screen.width - w - 14, 54, w, h);
            GUI.DrawTexture(panel, darkBg);
            GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 2), goldAccent);
            GUI.Label(new Rect(panel.x + 10, panel.y + 7, w - 20, 22), Ar($"مهام المقالب ({gm.pranksCompleted}/{gm.totalPranks})"), BoldLabel(13, new Color(1f, 0.8f, 0.25f), TextAnchor.MiddleRight));

            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                float y = panel.y + 34 + i * 42;
                GUI.DrawTexture(new Rect(panel.x + 8, y, w - 16, 37), rowBg);
                Color titleCol = s.isCompleted ? new Color(0.3f, 0.9f, 0.5f) : (s.isArmed ? new Color(1f, 0.82f, 0.25f) : Color.white);
                string badge = s.isCompleted ? " [تم]" : (s.isArmed ? " [جاهز]" : "");
                GUI.Label(new Rect(panel.x + 14, y + 1, w - 28, 19), Ar(s.spec.displayName + badge), BoldLabel(12, titleCol, TextAnchor.MiddleRight));
                GUI.Label(new Rect(panel.x + 14, y + 19, w - 28, 16), Ar(s.spec.roomLabel), BoldLabel(10, new Color(0.75f, 0.8f, 0.88f), TextAnchor.MiddleRight));
            }
        }

        // Draws the bottom-left bar listing the Arabic names of items currently carried by Om Omar.
        private void DrawCarryingBar(GameManager gm)
        {
            string items = "مفيش حاجة";
            if (gm.Player != null && gm.Player.carriedItems.Count > 0)
            {
                var names = new List<string>(gm.Player.carriedItems.Count);
                foreach (var id in gm.Player.carriedItems) names.Add(PrankSystem.GetItemDisplayName(id));
                items = string.Join("، ", names);
            }
            Rect bar = new Rect(14, Screen.height - 46, 430, 32);
            GUI.DrawTexture(bar, darkBg);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width, 2), goldAccent);
            GUI.Label(new Rect(bar.x + 10, bar.y + 1, bar.width - 20, bar.height - 2), Ar($"شايل: {items}"), BoldLabel(13, new Color(1f, 0.85f, 0.45f), TextAnchor.MiddleRight));
        }

        // Renders the green toast notification banner at top center.
        private void DrawToastBanner(string text)
        {
            Rect r = new Rect((Screen.width - 520) * 0.5f, 56, 520, 38);
            GUI.DrawTexture(r, silhouetteDoneBg);
            GUI.Label(r, Ar(text), BoldLabel(14, Color.white, TextAnchor.MiddleCenter));
        }

        // Draws a centered two-button modal dialog used for Pause, Victory, and Game Over screens.
        private void DrawModal(string title, string btn1, System.Action act1, string btn2, System.Action act2)
        {
            Rect box = new Rect((Screen.width - 360) * 0.5f, (Screen.height - 205) * 0.5f, 360, 205);
            GUI.DrawTexture(box, darkBg);
            GUI.Label(new Rect(box.x + 10, box.y + 20, box.width - 20, 42), Ar(title), BoldLabel(22, new Color(1f, 0.8f, 0.25f), TextAnchor.MiddleCenter));
            var btn = ArButton(15);
            if (GUI.Button(new Rect(box.x + 80, box.y + 82, 200, 40), Ar(btn1), btn)) act1?.Invoke();
            if (!string.IsNullOrEmpty(btn2) && GUI.Button(new Rect(box.x + 80, box.y + 134, 200, 40), Ar(btn2), btn)) act2?.Invoke();
        }

        // Builds a bold Arabic GUIStyle for labels with custom size, color, and alignment.
        private static GUIStyle BoldLabel(int size, Color col, TextAnchor align)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = GetArabicFont(),
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = align,
                normal = { textColor = col }
            };
        }

        // Builds a bold centered Arabic GUIStyle for clickable buttons.
        private static GUIStyle ArButton(int size)
        {
            return new GUIStyle(GUI.skin.button)
            {
                font = GetArabicFont(),
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        // Creates a 1x1 solid-color Texture2D for drawing HUD backgrounds and gold accent bars.
        private static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        // Procedurally draws a 32x32 RGBA32 glossy pointer cursor texture pixel-by-pixel.
        private static Texture2D BuildCursorTexture(Color mainCol, Color shineCol)
        {
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < s; y++)
            {
                int py = s - 1 - y; // top-down row
                for (int x = 0; x < s; x++)
                {
                    bool inBody = py >= 2 && py <= 24 && x >= 2 && x <= py && (py <= 18 || x <= 11);
                    bool inTail = py >= 18 && py <= 28 && Mathf.Abs((x - 9) - (py - 18) * 0.45f) <= 2.2f;
                    bool inside = inBody || inTail;
                    bool border = !inside && (
                        (py >= 1 && py <= 25 && x >= 1 && x <= py + 1 && (py <= 19 || x <= 12)) ||
                        (py >= 17 && py <= 29 && Mathf.Abs((x - 9) - (py - 18) * 0.45f) <= 3.3f));

                    if (inside) tex.SetPixel(x, y, x < 7 && py < 16 ? shineCol : mainCol);
                    else if (border) tex.SetPixel(x, y, new Color(0.10f, 0.10f, 0.14f, 1f));
                    else tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
