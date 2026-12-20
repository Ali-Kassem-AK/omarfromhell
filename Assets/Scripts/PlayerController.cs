using System.Collections.Generic;
using UnityEngine;

namespace OmarFromHell
{
    // Controls Om Omar's 3D movement, mouse click pathing, interactions, inventory, and respawn.
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 4.2f;
        public float runSpeed = 6.5f;
        public float interactRange = 1.9f;

        public bool isHidden { get; set; }
        public bool isBusy { get; set; }
        public HidingWardrobe currentWardrobe { get; set; }
        public List<string> carriedItems { get; } = new List<string>();

        private Vector3? moveTarget;
        private MonoBehaviour pendingInteractable;
        private Vector3 finalClickGoal;
        private bool hasMultiFloorGoal;
        private float portalCooldown;
        private float noiseTimer;
        private Vector3 spawnPoint;
        private CharacterRig rig;

        // Saves the starting spawn position and caches the CharacterRig for animations.
        private void Awake()
        {
            spawnPoint = transform.position;
            rig = GetComponent<CharacterRig>();
        }

        // Processes keyboard movement, mouse clicks, hiding exit, and E key interaction every frame.
        private void Update()
        {
            if (portalCooldown > 0f) portalCooldown -= Time.deltaTime;
            var gm = GameManager.Instance;
            if (gm == null || !gm.isPlaying || gm.isPaused || gm.isIntroActive || MediaManager.IsFullScreenVideoPlaying)
                return;

            if (isHidden)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
                    currentWardrobe?.Exit(this);
                return;
            }

            if (isBusy) return;

            HandleKeyboardMovement();
            HandleMouseClick();
            StepTowardTarget();

            if (Input.GetKeyDown(KeyCode.E))
                TryInteractNearby();
        }

        // Reads WASD/Arrow keys for 3D X/Z movement and Left Shift for sprinting.
        private void HandleKeyboardMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) < 0.05f && Mathf.Abs(v) < 0.05f) return;

            CancelClickNavigation();
            Vector2 dir = new Vector2(h, v);
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
            MoveHorizontal(dir.x, speed, dir.y);
        }

        // Raycasts from the mouse cursor on left-click to move to or interact with clicked objects.
        private void HandleMouseClick()
        {
            if (!Input.GetMouseButtonDown(0) || Camera.main == null) return;

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 80f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider.gameObject.layer == 2) continue;
                if (hit.collider.GetComponentInParent<PlayerController>() != null) continue;

                var item = hit.collider.GetComponentInParent<InteractableItem>();
                if (item != null && !item.isCollected) { SetClickGoal(item.transform.position, item); return; }

                var spot = hit.collider.GetComponentInParent<PrankSpot>();
                if (spot != null && !spot.isArmed && !spot.isCompleted) { SetClickGoal(spot.transform.position, spot); return; }

                var wardrobe = hit.collider.GetComponentInParent<HidingWardrobe>();
                if (wardrobe != null) { SetClickGoal(wardrobe.transform.position, wardrobe); return; }

                var exitDoor = hit.collider.GetComponentInParent<EscapeExitDoor>();
                if (exitDoor != null) { SetClickGoal(exitDoor.transform.position, exitDoor); return; }

                var portal = hit.collider.GetComponentInParent<FloorPortal>();
                if (portal != null) { SetClickGoal(portal.transform.position, portal); return; }

                if (hit.collider.bounds.size.x > 1.5f)
                {
                    SetClickGoal(new Vector3(hit.point.x, hit.point.y, transform.position.z), null);
                    return;
                }
            }
        }

        // Stores the clicked destination and checks if the player needs to change floors.
        private void SetClickGoal(Vector3 goal, MonoBehaviour interactable)
        {
            finalClickGoal = goal;
            pendingInteractable = interactable;
            hasMultiFloorGoal = Mathf.Abs(goal.y - transform.position.y) > 1.8f;
            PlanNextStep();
        }

        // Directs the player to the right staircase door first if the goal is on another floor.
        private void PlanNextStep()
        {
            if (Mathf.Abs(finalClickGoal.y - transform.position.y) > 1.8f)
            {
                int dir = finalClickGoal.y > transform.position.y ? 1 : -1;
                var portal = FloorPortal.FindOnFloor(GameManager.GetFloorIndex(transform.position.y), dir);
                if (portal != null)
                {
                    moveTarget = new Vector3(portal.transform.position.x, transform.position.y, transform.position.z);
                    return;
                }
            }

            hasMultiFloorGoal = false;
            moveTarget = new Vector3(finalClickGoal.x, transform.position.y, transform.position.z);
        }

        // Walks step-by-step toward the clicked target, uses stairs if needed, then triggers interaction.
        private void StepTowardTarget()
        {
            if (!moveTarget.HasValue)
            {
                rig?.SetMoving(false, false);
                return;
            }

            float dx = moveTarget.Value.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.35f)
            {
                MoveHorizontal(Mathf.Sign(dx), walkSpeed);
                return;
            }

            moveTarget = null;
            rig?.SetMoving(false, false);

            if (hasMultiFloorGoal && portalCooldown <= 0f)
            {
                int dir = finalClickGoal.y > transform.position.y ? 1 : -1;
                var portal = FloorPortal.FindOnFloor(GameManager.GetFloorIndex(transform.position.y), dir);
                if (portal != null)
                {
                    portal.Use(this);
                    portalCooldown = 0.45f;
                    PlanNextStep();
                    return;
                }
            }

            if (pendingInteractable != null)
            {
                ExecuteInteraction(pendingInteractable);
                pendingInteractable = null;
            }
        }

        // Moves Om Omar inside clamped X/Z room bounds, rotates to face movement, and emits footstep noise.
        private void MoveHorizontal(float dirX, float speed, float dirZ = 0f)
        {
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + dirX * speed * Time.deltaTime, -11.2f, 11.2f);
            pos.z = Mathf.Clamp(pos.z + dirZ * speed * Time.deltaTime, -1.6f, 1.35f);
            transform.position = pos;

            Vector3 look = new Vector3(dirX, 0f, dirZ);
            if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(look);
            bool running = speed > walkSpeed + 0.5f;
            rig?.SetMoving(true, running);

            noiseTimer -= Time.deltaTime;
            if (noiseTimer <= 0f)
            {
                noiseTimer = 0.45f;
                EnemyAI.ReportNoise(transform.position, running ? 7.5f : 3.2f);
            }
        }

        // Checks nearby colliders within interactRange when E is pressed and interacts with the first valid object.
        private void TryInteractNearby()
        {
            Collider[] cols = Physics.OverlapSphere(transform.position, interactRange);
            foreach (var c in cols)
            {
                var item = c.GetComponentInParent<InteractableItem>();
                if (item != null && !item.isCollected) { ExecuteInteraction(item); return; }

                var spot = c.GetComponentInParent<PrankSpot>();
                if (spot != null && !spot.isArmed && !spot.isCompleted) { ExecuteInteraction(spot); return; }

                var exit = c.GetComponentInParent<EscapeExitDoor>();
                if (exit != null) { ExecuteInteraction(exit); return; }

                var wardrobe = c.GetComponentInParent<HidingWardrobe>();
                if (wardrobe != null) { ExecuteInteraction(wardrobe); return; }

                var portal = c.GetComponentInParent<FloorPortal>();
                if (portal != null && portalCooldown <= 0f) { ExecuteInteraction(portal); return; }
            }
        }

        // Runs the matching action for an item, prank spot, wardrobe, exit door, or staircase portal.
        private void ExecuteInteraction(MonoBehaviour target)
        {
            if (target is InteractableItem item) item.Collect(this);
            else if (target is PrankSpot spot) GameManager.Instance?.Pranks?.TrySetupPrank(spot, this);
            else if (target is HidingWardrobe w) w.Enter(this);
            else if (target is EscapeExitDoor door) door.TryEscape(this);
            else if (target is FloorPortal portal) { portal.Use(this); portalCooldown = 0.45f; }
        }

        // Checks whether the player is currently carrying a specific prank item.
        public bool HasItem(string itemName) => carriedItems.Contains(itemName);

        // Adds a collected item to inventory, plays grab SFX, and shows a toast message.
        public void AddItem(string itemName)
        {
            if (!carriedItems.Contains(itemName)) carriedItems.Add(itemName);
            MediaManager.Instance?.PlayFoley("grab");
            GameManager.Instance?.Hud?.ShowToast($"خدت: {PrankSystem.GetItemDisplayName(itemName)}");
        }

        // Removes a prank item from inventory after arming its prank.
        public void ConsumeItem(string itemName) => carriedItems.Remove(itemName);

        // Clears any active click-to-move destination or queued interaction.
        public void CancelClickNavigation()
        {
            moveTarget = null;
            pendingInteractable = null;
            hasMultiFloorGoal = false;
        }

        // Safely teleports Om Omar back to spawn after being caught (toggling CharacterController).
        public void RespawnSafe()
        {
            CancelClickNavigation();
            if (currentWardrobe != null) currentWardrobe.ForceEvict(this);
            isHidden = false;
            isBusy = false;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = spawnPoint;
            Physics.SyncTransforms();
            if (cc != null) cc.enabled = true;
        }
    }
}
