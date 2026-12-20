using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OmarFromHell
{
    // Helper that binds all collectible items, hiding wardrobes, and staircase portals in the scene.
    public static class HouseInteractables
    {
        // Finds items, wardrobes, and stair doors by name, attaches components, and links floor portals.
        public static void WireAllInScene()
        {
            foreach (var spec in PrankSystem.AllPranks)
            {
                var obj = GameObject.Find("Item_" + spec.requiredItem);
                if (obj == null) continue;
                var item = obj.GetComponent<InteractableItem>() ?? obj.AddComponent<InteractableItem>();
                item.itemName = spec.requiredItem;
                if (obj.GetComponent<Collider>() == null) obj.AddComponent<BoxCollider>().isTrigger = true;
            }

            string[] wardrobeNames = { "Wardrobe_Basement", "Wardrobe_1F_Hallway", "Wardrobe_3F_Office", "Wardrobe_3F_Bedroom" };
            foreach (var wName in wardrobeNames)
            {
                var obj = GameObject.Find(wName);
                if (obj == null) continue;
                if (obj.GetComponent<HidingWardrobe>() == null) obj.AddComponent<HidingWardrobe>();
                if (obj.GetComponent<Collider>() == null) obj.AddComponent<BoxCollider>().isTrigger = true;
            }

            var portals = new List<FloorPortal>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>())
            {
                if (tr.name != "StairsBadge" || tr.parent == null) continue;
                var p = tr.parent.GetComponent<FloorPortal>() ?? tr.parent.gameObject.AddComponent<FloorPortal>();
                p.floorIndex = GameManager.GetFloorIndex(tr.parent.position.y);
                if (tr.parent.GetComponent<Collider>() == null) tr.parent.gameObject.AddComponent<BoxCollider>().isTrigger = true;
                portals.Add(p);
            }
            FloorPortal.LinkAll(portals);
        }
    }

    // Collectible prank item that floats, spins, and rebuilds missing procedural lathe meshes.
    public class InteractableItem : MonoBehaviour
    {
        public string itemName;
        public bool isCollected;

        private Vector3 startPos;

        // Stores the item's base height for bobbing and builds any missing procedural 3D meshes.
        private void Awake()
        {
            startPos = transform.position;
            RepairMissingMeshes();
        }

        // Generates procedural lathe meshes for bottles, salt jar, and horn parts if MeshFilter is empty.
        private void RepairMissingMeshes()
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null) continue;
                string n = mf.name;
                if (n == "Bottle")           mf.sharedMesh = BuildLathe(0.15f, 0.16f, 0.42f, 0.02f);
                else if (n == "Label")       mf.sharedMesh = BuildLathe(0.163f, 0.163f, 0.17f, 0.13f);
                else if (n == "SaltJar")     mf.sharedMesh = BuildLathe(0.13f, 0.12f, 0.34f, 0.01f);
                else if (n == "SaltLabel")   mf.sharedMesh = BuildLathe(0.133f, 0.128f, 0.14f, 0.11f);
                else if (n == "RubberBulb")  mf.sharedMesh = BuildLathe(0.08f, 0.08f, 0.22f, -0.11f, true);
                else if (n == "TrumpetBell") mf.sharedMesh = BuildLathe(0.04f, 0.14f, 0.34f, 0f);
            }
        }

        // Procedurally generates a 3D surface-of-revolution mesh (16 segments, 6 rings) with smooth normals.
        private static Mesh BuildLathe(float rBot, float rTop, float h, float y0, bool bulb = false)
        {
            const int segs = 16;
            const int rings = 6;
            var verts = new Vector3[(rings + 1) * (segs + 1)];
            var tris = new int[rings * segs * 6];
            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float rad = bulb ? Mathf.Sin(t * Mathf.PI) * 0.12f : Mathf.Lerp(rBot, rTop, t * t);
                float y = y0 + t * h;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    verts[r * (segs + 1) + s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                }
            }
            int ti = 0;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * (segs + 1) + s, i1 = i0 + segs + 1;
                    tris[ti++] = i0; tris[ti++] = i1; tris[ti++] = i0 + 1;
                    tris[ti++] = i0 + 1; tris[ti++] = i1; tris[ti++] = i1 + 1;
                }
            var m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        // Animates the uncollected item with a gentle up/down sine bob and continuous Y rotation.
        private void Update()
        {
            if (isCollected) return;
            transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.06f);
            transform.Rotate(0f, 45f * Time.deltaTime, 0f);
        }

        // Marks the item collected, adds it to player inventory, and hides the 3D object.
        public void Collect(PlayerController player)
        {
            if (isCollected) return;
            isCollected = true;
            player.AddItem(itemName);
            gameObject.SetActive(false);
        }
    }

    // Staircase door that connects adjacent floors for both the player and Omar.
    public class FloorPortal : MonoBehaviour
    {
        private static readonly List<FloorPortal> All = new List<FloorPortal>();

        public int floorIndex;
        public int direction; // +1 = up, -1 = down
        public FloorPortal destination;

        // Sorts staircase doors on each floor (left = down, right = up) and links matching destination doors.
        public static void LinkAll(List<FloorPortal> list)
        {
            All.Clear();
            All.AddRange(list);

            var byFloor = new Dictionary<int, List<FloorPortal>>();
            foreach (var p in list)
            {
                if (!byFloor.ContainsKey(p.floorIndex)) byFloor[p.floorIndex] = new List<FloorPortal>();
                byFloor[p.floorIndex].Add(p);
            }

            foreach (var kv in byFloor)
            {
                var floorPortals = kv.Value;
                floorPortals.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
                int f = kv.Key;

                if (floorPortals.Count == 1)
                {
                    floorPortals[0].direction = f == 0 ? 1 : -1;
                }
                else
                {
                    floorPortals[0].direction = -1; // Left door = Down
                    floorPortals[floorPortals.Count - 1].direction = 1; // Right door = Up
                }
            }

            foreach (var p in list)
            {
                int targetFloor = p.floorIndex + p.direction;
                if (!byFloor.TryGetValue(targetFloor, out var targetList) || targetList.Count == 0) continue;
                p.destination = targetList.Find(t => t.direction == -p.direction) ?? targetList[0];
            }
        }

        // Finds a staircase portal on a given floor going up (+1) or down (-1).
        public static FloorPortal FindOnFloor(int floor, int dir)
        {
            return All.Find(p => p.floorIndex == floor && p.direction == dir && p.destination != null);
        }

        // Picks a random connected staircase portal on the specified floor for Omar's patrol.
        public static FloorPortal PickRandomOnFloor(int floor)
        {
            var matches = All.FindAll(p => p.floorIndex == floor && p.destination != null);
            return matches.Count > 0 ? matches[UnityEngine.Random.Range(0, matches.Count)] : null;
        }

        // Returns the floor-level Y coordinate at the bottom of this door's collider.
        public float GetFloorY()
        {
            var col = GetComponent<Collider>();
            return col != null ? col.bounds.min.y : transform.position.y;
        }

        // Teleports a character (Omar or player) to the linked floor portal and plays door SFX.
        public void Use(Transform character)
        {
            if (destination == null) return;
            Vector3 dst = destination.transform.position;
            character.position = new Vector3(dst.x, destination.GetFloorY(), character.position.z);
            MediaManager.Instance?.PlayFoley("door");
        }

        // Notifies Omar if he saw the player use the stairs, then teleports the player to the next floor.
        public void Use(PlayerController player)
        {
            if (destination == null) return;
            GameManager.Instance?.Enemy?.NotifyPlayerUsedPortal(this, player.transform.position);
            Use(player.transform);
        }
    }

    // Wardrobe that lets Om Omar hide from Omar Farag and plays the level start intro exit.
    public class HidingWardrobe : MonoBehaviour
    {
        private static readonly List<HidingWardrobe> All = new List<HidingWardrobe>();

        private bool isTransitioning;
        private Vector3 exitPosition;

        // Registers this wardrobe in the global list and computes the standing exit position in front of it.
        private void Awake()
        {
            if (!All.Contains(this)) All.Add(this);
            exitPosition = transform.position + new Vector3(0f, 0f, -0.85f);
        }

        // Looks up a hiding wardrobe in the scene by its GameObject name.
        public static HidingWardrobe FindByName(string objName) => All.Find(w => w.name == objName);

        // Starts the smooth slide-in coroutine to hide the player inside this wardrobe.
        public void Enter(PlayerController player)
        {
            if (isTransitioning || player.isHidden) return;
            StartCoroutine(EnterRoutine(player));
        }

        // Starts the smooth slide-out coroutine so the player leaves the wardrobe.
        public void Exit(PlayerController player)
        {
            if (isTransitioning || !player.isHidden) return;
            StartCoroutine(ExitRoutine(player, null));
        }

        // Places Om Omar inside the hallway wardrobe and walks her out at level start.
        public void PlayIntroExit(PlayerController player, Action onDone)
        {
            player.isHidden = true;
            player.currentWardrobe = this;
            player.transform.position = transform.position;
            StartCoroutine(ExitRoutine(player, onDone));
        }

        // Immediately pulls the player out of the wardrobe when caught or respawned.
        public void ForceEvict(PlayerController player)
        {
            StopAllCoroutines();
            isTransitioning = false;
            player.isHidden = false;
            player.isBusy = false;
            player.currentWardrobe = null;
            player.transform.position = exitPosition;
        }

        // Plays creak noise, alerts Omar if he saw it, and smoothly slides the player inside.
        private IEnumerator EnterRoutine(PlayerController player)
        {
            isTransitioning = true;
            player.isBusy = true;
            MediaManager.Instance?.PlayFoley("creak");
            EnemyAI.ReportNoise(transform.position, 4.5f);
            GameManager.Instance?.Enemy?.NotifyPlayerEnteredWardrobe(this, player.transform.position);

            Vector3 start = player.transform.position;
            Vector3 inside = transform.position + new Vector3(0f, 0f, 0.1f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                player.transform.position = Vector3.Lerp(start, inside, t / 0.45f);
                yield return null;
            }
            player.transform.position = inside;
            player.isHidden = true;
            player.isBusy = false;
            player.currentWardrobe = this;
            isTransitioning = false;
        }

        // Smoothly moves the player back out of the wardrobe and invokes optional completion callback.
        private IEnumerator ExitRoutine(PlayerController player, Action onDone)
        {
            isTransitioning = true;
            player.isBusy = true;
            MediaManager.Instance?.PlayFoley("creak");

            Vector3 start = player.transform.position;
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            for (float t = 0f; t < 0.55f; t += Time.deltaTime)
            {
                player.transform.position = Vector3.Lerp(start, exitPosition, t / 0.55f);
                yield return null;
            }
            player.transform.position = exitPosition;
            player.isHidden = false;
            player.isBusy = false;
            player.currentWardrobe = null;
            isTransitioning = false;
            onDone?.Invoke();
        }
    }

    // Procedurally built Dining Room exit door that stays locked until all 5 pranks are completed.
    public class EscapeExitDoor : MonoBehaviour
    {
        public bool isUnlocked { get; private set; }
        public string SignLabel { get; private set; }
        public Vector3 SignWorldPos => transform.position + new Vector3(-0.35f, 2.55f, -0.62f);
        private Renderer panelRenderer;
        private GameObject lockVisual;
        private Light glowLight;

        // Creates the 3D exit door, padlock, red/green Point Light, and trigger collider if not already present.
        public static EscapeExitDoor EnsureDiningRoomExit()
        {
            var existing = FindAnyObjectByType<EscapeExitDoor>();
            if (existing != null) return existing;

            var root = new GameObject("EscapeExitDoor");
            root.transform.position = new Vector3(11.15f, 0f, -0.15f);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.15f, 0f);
            col.size = new Vector3(1.1f, 2.4f, 1.6f);

            var door = root.AddComponent<EscapeExitDoor>();

            // Frame + Door Panel + Knob
            MakePart(root.transform, "Frame", new Vector3(0.14f, 1.18f, 0f), new Vector3(0.18f, 2.38f, 1.42f), new Color(0.24f, 0.14f, 0.08f));
            var panel = MakePart(root.transform, "Panel", new Vector3(0.06f, 1.15f, 0f), new Vector3(0.16f, 2.24f, 1.24f), new Color(0.56f, 0.24f, 0.14f));
            door.panelRenderer = panel.GetComponent<Renderer>();
            MakePart(root.transform, "Knob", new Vector3(-0.08f, 1.05f, -0.42f), new Vector3(0.12f, 0.12f, 0.12f), new Color(0.95f, 0.78f, 0.22f));

            // Lock bar + gold padlock (hidden when unlocked)
            door.lockVisual = new GameObject("LockVisual");
            door.lockVisual.transform.SetParent(root.transform, false);
            MakePart(door.lockVisual.transform, "LockBar", new Vector3(-0.06f, 1.15f, 0f), new Vector3(0.08f, 0.14f, 1.32f), new Color(0.75f, 0.16f, 0.14f));
            MakePart(door.lockVisual.transform, "Padlock", new Vector3(-0.10f, 1.08f, 0f), new Vector3(0.14f, 0.24f, 0.22f), new Color(0.96f, 0.76f, 0.18f));

            var lightObj = new GameObject("ExitGlow");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(-0.6f, 1.8f, -0.6f);
            door.glowLight = lightObj.AddComponent<Light>();
            door.glowLight.type = LightType.Point;
            door.glowLight.range = 4.5f;
            door.glowLight.intensity = 2.5f;
            door.glowLight.color = new Color(1f, 0.28f, 0.22f);

            door.RefreshSign(0, 5);
            return door;
        }

        // Helper to spawn a colored 3D Cube primitive part under a parent transform.
        private static GameObject MakePart(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
            return go;
        }

        // Updates the Arabic door sign text to show locked progress or unlocked status.
        public void RefreshSign(int done, int total)
        {
            SignLabel = isUnlocked ? "الباب اتفتح!" : $"مقفول ({done}/{total})";
        }

        // Unlocks the door, turns the panel and light green, hides the padlock, and plays unlock SFX.
        public void Unlock()
        {
            isUnlocked = true;
            if (panelRenderer != null) panelRenderer.material.color = new Color(0.18f, 0.76f, 0.42f);
            if (lockVisual != null) lockVisual.SetActive(false);
            if (glowLight != null) glowLight.color = new Color(0.22f, 0.95f, 0.48f);
            RefreshSign(5, 5);
            MediaManager.Instance?.PlayFoley("unlock");
        }

        // Lets the player escape if unlocked; otherwise plays locked SFX and shows remaining prank count.
        public void TryEscape(PlayerController player)
        {
            if (!isUnlocked)
            {
                MediaManager.Instance?.PlayFoley("locked");
                var gm = GameManager.Instance;
                gm?.Hud?.ShowToast($"مقفول! خلص كل المقالب الأول ({gm.pranksCompleted}/{gm.totalPranks})");
                return;
            }
            StartCoroutine(EscapeRoutine(player));
        }

        // Walks Om Omar outside into the yard and notifies GameManager to play the Ending video.
        private IEnumerator EscapeRoutine(PlayerController player)
        {
            player.isBusy = true;
            MediaManager.Instance?.PlayFoley("door");
            Vector3 start = player.transform.position;
            Vector3 yard = transform.position + new Vector3(2.4f, 0f, 0f);
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            for (float t = 0f; t < 0.75f; t += Time.deltaTime)
            {
                player.transform.position = Vector3.Lerp(start, yard, t / 0.75f);
                yield return null;
            }
            GameManager.Instance?.OnPlayerEscaped();
        }
    }
}
