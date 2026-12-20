using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OmarFromHell
{
    // Data definition for a single prank (names, room, required item, points, color, and SFX).
    [System.Serializable]
    public struct PrankSpec
    {
        public string prankName;
        public string displayName;
        public string roomLabel;
        public string requiredItem;
        public string itemDisplayName;
        public int points;
        public Color fxColor;
        public string sfxKey;
    }

    // Component attached to each prank location in the house to track armed/completed state.
    public class PrankSpot : MonoBehaviour
    {
        public PrankSpec spec;
        public bool isArmed;
        public bool isCompleted;
    }

    // Manages all 5 pranks, arming animations, Omar's reactions, and 3D burst cube effects.
    public class PrankSystem : MonoBehaviour
    {
        public List<PrankSpot> Spots { get; } = new List<PrankSpot>();

        public static readonly PrankSpec[] AllPranks =
        {
            new PrankSpec { prankName = "Foamy Bathroom Slide",    displayName = "زحليقة الحمام",        roomLabel = "الحمام - الدور 1",        requiredItem = "Shampoo Pump Bottle",   itemDisplayName = "أزازة الشامبو",        points = 200, fxColor = new Color(0.85f, 0.96f, 1f), sfxKey = "soap" },
            new PrankSpec { prankName = "Confetti Living Room Pop", displayName = "مقلب الورق في الصالة", roomLabel = "الصالة - الدور 2",        requiredItem = "Confetti Tissue Box",   itemDisplayName = "علبة مناديل ورق ملون", points = 200, fxColor = new Color(1f, 0.72f, 0.15f), sfxKey = "confetti" },
            new PrankSpec { prankName = "Salty Mint Tea",          displayName = "الشاي بالنعناع المملح", roomLabel = "المطبخ الكبير - الدور 2", requiredItem = "Kitchen Salt Container", itemDisplayName = "علبة الملح",           points = 200, fxColor = new Color(0.65f, 0.92f, 0.55f), sfxKey = "tea" },
            new PrankSpec { prankName = "Bouncy Dining Chair",     displayName = "كرسي السفرة المفاجئ",  roomLabel = "السفرة - الدور 1",        requiredItem = "Brass Squeeze Horn",    itemDisplayName = "زمارة الضغط",          points = 200, fxColor = new Color(1f, 0.55f, 0.25f), sfxKey = "horn" },
            new PrankSpec { prankName = "Computer Desk Scare",     displayName = "فزعة مكتب الكمبيوتر",  roomLabel = "المكتب - الدور 3",        requiredItem = "Twin-Bell Alarm Clock", itemDisplayName = "منبه بجرسين",          points = 200, fxColor = new Color(1f, 0.35f, 0.35f), sfxKey = "alarm" },
        };

        // Translates an internal item key into its Egyptian Arabic display name.
        public static string GetItemDisplayName(string itemKey)
        {
            foreach (var p in AllPranks) if (p.requiredItem == itemKey) return p.itemDisplayName;
            return itemKey;
        }

        // Finds the 5 PrankSpot objects in the scene, assigns their PrankSpec, and ensures trigger colliders.
        public void BindScenePranks()
        {
            Spots.Clear();
            foreach (var spec in AllPranks)
            {
                var obj = GameObject.Find("PrankSpot_" + spec.prankName);
                if (obj == null) continue;
                var spot = obj.GetComponent<PrankSpot>() ?? obj.AddComponent<PrankSpot>();
                spot.spec = spec;
                if (obj.GetComponent<Collider>() == null)
                {
                    var col = obj.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = new Vector3(1.6f, 1.6f, 1.4f);
                }
                Spots.Add(spot);
            }
        }

        // Checks if the player has the required item and starts arming the prank if valid.
        public void TrySetupPrank(PrankSpot spot, PlayerController player)
        {
            if (spot.isArmed || spot.isCompleted || player.isBusy) return;
            if (!player.HasItem(spot.spec.requiredItem))
            {
                GameManager.Instance?.Hud?.ShowToast($"محتاج: {spot.spec.itemDisplayName}");
                return;
            }
            StartCoroutine(SetupRoutine(spot, player));
        }

        // Plays Om Omar's 1.4s setup animation, consumes the item, arms the prank, and alerts Omar.
        private IEnumerator SetupRoutine(PrankSpot spot, PlayerController player)
        {
            player.isBusy = true;
            player.CancelClickNavigation();
            MediaManager.Instance?.PlayVoice("OmOmar", "SetupPrank");
            MediaManager.Instance?.PlayFoley(spot.spec.sfxKey);

            var rig = player.GetComponent<CharacterRig>();
            float t = 0f;
            while (t < 1.4f)
            {
                t += Time.deltaTime;
                rig?.PlaySetupPose(t);
                yield return null;
            }
            rig?.ResetPose();

            player.ConsumeItem(spot.spec.requiredItem);
            spot.isArmed = true;
            player.isBusy = false;
            GameManager.Instance?.Enemy?.GoToPrank(spot.transform.position);
            GameManager.Instance?.Hud?.ShowToast($"المقلب جاهز: {spot.spec.displayName}!");
        }

        // Starts Omar's prank reaction when he walks into an armed prank spot.
        public void TriggerPrankOnOmar(PrankSpot spot, EnemyAI omar)
        {
            if (spot.isCompleted || omar.isReactingToPrank) return;
            StartCoroutine(ReactionRoutine(spot, omar));
        }

        // Triggers camera zoom/shake, 3D burst cubes, Omar's slip/hop animation, and registers prank completion.
        private IEnumerator ReactionRoutine(PrankSpot spot, EnemyAI omar)
        {
            omar.isReactingToPrank = true;
            spot.isArmed = false;

            var cam = Camera.main ? Camera.main.GetComponent<CameraFollow>() : null;
            cam?.TriggerFocusAndShake(spot.transform.position, 2.0f, 0.25f);
            MediaManager.Instance?.PlayFoley(spot.spec.sfxKey);
            SpawnBurstFX(spot.transform.position + Vector3.up * 0.9f, spot.spec.fxColor);

            var rig = omar.GetComponent<CharacterRig>();
            bool isBathroomSlip = spot.spec.sfxKey == "soap";
            float t = 0f;
            while (t < 2.1f)
            {
                t += Time.deltaTime;
                rig?.PlayReactionPose(t, isBathroomSlip);
                yield return null;
            }
            rig?.ResetPose();

            spot.isCompleted = true;
            omar.isReactingToPrank = false;
            GameManager.Instance?.RegisterPrankCompleted(spot.spec.displayName, spot.spec.points);
        }

        // Spawns a colored 3D cube burst at the prank location.
        private void SpawnBurstFX(Vector3 pos, Color color)
        {
            StartCoroutine(BurstRoutine(pos, color));
        }

        // Creates 24 rotating 3D cubes simulated with gravity (9.8 m/s^2) and cleans them up after 1.3s.
        private IEnumerator BurstRoutine(Vector3 pos, Color color)
        {
            const int count = 24;
            var pieces = new Transform[count];
            var vels = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(p.GetComponent<Collider>());
                p.transform.position = pos;
                p.transform.localScale = Vector3.one * Random.Range(0.08f, 0.16f);
                p.GetComponent<Renderer>().material.color = Color.Lerp(color, Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f), 0.45f);
                pieces[i] = p.transform;
                vels[i] = new Vector3(Random.Range(-2.8f, 2.8f), Random.Range(2.5f, 5.2f), Random.Range(-1.2f, 1.2f));
            }

            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    vels[i].y -= 9.8f * Time.deltaTime;
                    pieces[i].position += vels[i] * Time.deltaTime;
                    pieces[i].Rotate(220f * Time.deltaTime, 180f * Time.deltaTime, 0f);
                }
                yield return null;
            }

            foreach (var p in pieces) Destroy(p.gameObject);
        }
    }
}
