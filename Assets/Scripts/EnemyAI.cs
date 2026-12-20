using System.Collections;
using UnityEngine;

namespace OmarFromHell
{
    // Seven stealth AI states for Omar Farag.
    public enum AIState { Patrol, Suspicious, Chase, InvestigateLKP, Search, InspectCloset, Return }

    // Controls Omar Farag's 7-state stealth AI, 3D vision cone, hearing, patrol, and catch sequence.
    public class EnemyAI : MonoBehaviour
    {
        public AIState state = AIState.Patrol;
        public float patrolSpeed = 2.6f;
        public float chaseSpeed = 4.6f;
        public float viewDistance = 9.5f;
        public float viewHalfAngle = 55f;
        public float catchDistance = 1.25f;

        public bool isReactingToPrank { get; set; }
        public bool isCatching { get; private set; }

        private Vector3 lastKnownPos;
        private int lastSeenFloor;
        private bool hasVisualContact;
        private float stateTimer;
        private float patrolDir = 1f;
        private float floorSwitchTimer = 11f;
        private FloorPortal targetPortal;
        private HidingWardrobe witnessedWardrobe;
        private Vector3 spawnPoint;
        private Quaternion spawnRotation;
        private CharacterRig rig;

        // Saves Omar's initial 2F spawn position/rotation and caches CharacterRig.
        private void Awake()
        {
            spawnPoint = transform.position;
            spawnRotation = transform.rotation;
            rig = GetComponent<CharacterRig>();
        }

        // Safely teleports Omar back to his 2F spawn point and resets AI state to Patrol.
        public void RespawnSafe()
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(spawnPoint, spawnRotation);
            Physics.SyncTransforms();
            if (cc != null) cc.enabled = true;
            state = AIState.Patrol;
            patrolDir = 1f;
            hasVisualContact = false;
            targetPortal = null;
            witnessedWardrobe = null;
            floorSwitchTimer = 11f;
            rig?.ResetPose();
        }

        // Starts a delayed trip to investigate a newly armed prank.
        public void GoToPrank(Vector3 pos) => StartCoroutine(GoToPrankDelayed(pos));

        // Waits 8 seconds so the player can escape/hide, then sends Omar to the armed prank location.
        private IEnumerator GoToPrankDelayed(Vector3 pos)
        {
            yield return new WaitForSeconds(8f);
            if (isCatching || state == AIState.Chase) yield break;
            lastKnownPos = pos;
            lastSeenFloor = GameManager.GetFloorIndex(pos.y);
            targetPortal = null;
            state = AIState.InvestigateLKP;
        }

        // Static helper used by footsteps and closets to alert Omar to nearby sounds.
        public static void ReportNoise(Vector3 sourcePos, float radius)
        {
            var ai = GameManager.Instance?.Enemy;
            if (ai != null) ai.OnHearNoise(sourcePos, radius);
        }

        // If Omar sees the player enter a wardrobe, switches to InspectCloset to catch them inside.
        public void NotifyPlayerEnteredWardrobe(HidingWardrobe wardrobe, Vector3 playerPos)
        {
            if (CanSeePoint(playerPos))
            {
                witnessedWardrobe = wardrobe;
                lastKnownPos = wardrobe.transform.position;
                lastSeenFloor = GameManager.GetFloorIndex(wardrobe.transform.position.y);
                state = AIState.InspectCloset;
                stateTimer = 4f;
            }
        }

        // If Omar sees the player take the stairs, records the destination floor to follow them.
        public void NotifyPlayerUsedPortal(FloorPortal portal, Vector3 playerPos)
        {
            if (portal == null || portal.destination == null) return;
            if (hasVisualContact || state == AIState.Chase || CanSeePoint(playerPos))
            {
                if (hasVisualContact) MediaManager.Instance?.PlayVoice("OmarFarag", "LostSight");
                hasVisualContact = false;
                lastKnownPos = portal.destination.transform.position;
                lastSeenFloor = portal.destination.floorIndex;
                state = AIState.InvestigateLKP;
                stateTimer = 6f;
            }
        }

        // Checks if a sound is within hearing range (reduced across floors) and turns Omar Suspicious.
        private void OnHearNoise(Vector3 pos, float radius)
        {
            if (isReactingToPrank || isCatching || state == AIState.Chase) return;

            int myFloor = GameManager.GetFloorIndex(transform.position.y);
            int noiseFloor = GameManager.GetFloorIndex(pos.y);
            float effectiveRadius = myFloor == noiseFloor ? radius : radius * 0.45f;

            if (Vector3.Distance(transform.position, pos) <= effectiveRadius)
            {
                lastKnownPos = pos;
                lastSeenFloor = noiseFloor;
                state = AIState.Suspicious;
                stateTimer = 2.5f;
            }
        }

        // Runs vision checks, executes the current AI state, and checks for armed pranks every frame.
        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.isPlaying || gm.isPaused || gm.isIntroActive || MediaManager.IsFullScreenVideoPlaying)
                return;
            if (isReactingToPrank || isCatching) return;

            UpdateVision();
            TickStateMachine();
            CheckArmedPranksNearby();
        }

        // Checks if Om Omar is visible; starts Chase on sight or InvestigateLKP when sight is lost.
        private void UpdateVision()
        {
            var player = GameManager.Instance.Player;
            if (player == null || player.isHidden)
            {
                if (hasVisualContact)
                {
                    hasVisualContact = false;
                    MediaManager.Instance?.PlayVoice("OmarFarag", "LostSight");
                }
                return;
            }

            if (CanSeePoint(player.transform.position))
            {
                if (!hasVisualContact && state != AIState.Chase)
                    MediaManager.Instance?.PlayVoice("OmarFarag", "Chase");

                hasVisualContact = true;
                lastKnownPos = player.transform.position;
                lastSeenFloor = GameManager.GetFloorIndex(player.transform.position.y);
                witnessedWardrobe = null;
                state = AIState.Chase;
            }
            else if (hasVisualContact)
            {
                hasVisualContact = false;
                MediaManager.Instance?.PlayVoice("OmarFarag", "LostSight");
                state = AIState.InvestigateLKP;
                stateTimer = 4.5f;
            }
        }

        // Tests same-floor, distance, FOV cone angle, and Physics.Raycast wall/closet occlusion.
        private bool CanSeePoint(Vector3 targetPos)
        {
            if (GameManager.GetFloorIndex(targetPos.y) != GameManager.GetFloorIndex(transform.position.y))
                return false;

            Vector3 eye = transform.position + Vector3.up * 1.3f;
            Vector3 target = targetPos + Vector3.up * 1.0f;
            Vector3 toTarget = target - eye;

            if (toTarget.magnitude > viewDistance) return false;
            if (Vector3.Angle(transform.forward, toTarget.normalized) > viewHalfAngle) return false;

            if (Physics.Raycast(eye, toTarget.normalized, out RaycastHit hit, toTarget.magnitude))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() != null) return true;
                if (hit.collider.GetComponentInParent<HidingWardrobe>() != null) return false;
                return false;
            }
            return true;
        }

        // Executes behavior for the active AI state (Patrol, Suspicious, Chase, Investigate, Search, InspectCloset, Return).
        private void TickStateMachine()
        {
            switch (state)
            {
                case AIState.Patrol:
                    PatrolFloor();
                    break;

                case AIState.Suspicious:
                    MoveTowardX(lastKnownPos.x, patrolSpeed * 0.85f);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) state = AIState.Patrol;
                    break;

                case AIState.Chase:
                    MoveTowardX(lastKnownPos.x, chaseSpeed);
                    var player = GameManager.Instance.Player;
                    if (player != null && !player.isHidden &&
                        GameManager.GetFloorIndex(player.transform.position.y) == GameManager.GetFloorIndex(transform.position.y) &&
                        Mathf.Abs(player.transform.position.x - transform.position.x) <= catchDistance)
                    {
                        StartCoroutine(CatchSequence(player));
                    }
                    break;

                case AIState.InvestigateLKP:
                    int myFloor = GameManager.GetFloorIndex(transform.position.y);
                    if (myFloor != lastSeenFloor)
                    {
                        var chasePortal = FloorPortal.FindOnFloor(myFloor, lastSeenFloor > myFloor ? 1 : -1);
                        if (chasePortal != null)
                        {
                            if (MoveTowardX(chasePortal.transform.position.x, patrolSpeed))
                                chasePortal.Use(transform);
                            break;
                        }
                        state = AIState.Search;
                        stateTimer = 3.5f;
                        break;
                    }
                    if (MoveTowardX(lastKnownPos.x, patrolSpeed))
                    {
                        state = AIState.Search;
                        stateTimer = 3.5f;
                    }
                    break;

                case AIState.Search:
                    rig?.SetMoving(false, false);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) state = AIState.Return;
                    break;

                case AIState.InspectCloset:
                    if (witnessedWardrobe == null) { state = AIState.Patrol; break; }
                    if (MoveTowardX(witnessedWardrobe.transform.position.x, chaseSpeed * 0.9f))
                    {
                        var p = GameManager.Instance.Player;
                        if (p != null && p.currentWardrobe == witnessedWardrobe)
                        {
                            witnessedWardrobe.ForceEvict(p);
                            StartCoroutine(CatchSequence(p));
                        }
                        witnessedWardrobe = null;
                        state = AIState.Return;
                    }
                    break;

                case AIState.Return:
                    state = AIState.Patrol;
                    break;
            }
        }

        // Walks back and forth along the current floor and periodically uses stairs to switch floors.
        private void PatrolFloor()
        {
            int floor = GameManager.GetFloorIndex(transform.position.y);

            if (targetPortal != null)
            {
                if (MoveTowardX(targetPortal.transform.position.x, patrolSpeed))
                {
                    targetPortal.Use(transform);
                    targetPortal = null;
                    floorSwitchTimer = Random.Range(10f, 15f);
                }
                return;
            }

            floorSwitchTimer -= Time.deltaTime;
            if (floorSwitchTimer <= 0f)
            {
                targetPortal = FloorPortal.PickRandomOnFloor(floor);
                if (targetPortal != null) return;
                floorSwitchTimer = 8f;
            }

            float limit = floor == 0 ? 3.4f : 9.5f;
            Vector3 p = transform.position;
            p.x += patrolDir * patrolSpeed * Time.deltaTime;
            if (p.x > limit) { p.x = limit; patrolDir = -1f; }
            else if (p.x < -limit) { p.x = -limit; patrolDir = 1f; }
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, patrolDir > 0f ? 90f : -90f, 0f);
            rig?.SetMoving(true, false);
        }

        // Moves Omar horizontally toward targetX and returns true once he arrives.
        private bool MoveTowardX(float targetX, float speed)
        {
            float dx = targetX - transform.position.x;
            if (Mathf.Abs(dx) <= 0.4f)
            {
                rig?.SetMoving(false, false);
                return true;
            }

            float limit = GameManager.GetFloorIndex(transform.position.y) == 0 ? 3.8f : 10.8f;
            float dir = Mathf.Sign(dx);
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x + dir * speed * Time.deltaTime, -limit, limit);
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);
            rig?.SetMoving(true, speed > patrolSpeed + 0.8f);
            return false;
        }

        // Triggers any armed prank on Omar's current floor when he walks close to it.
        private void CheckArmedPranksNearby()
        {
            var pranks = GameManager.Instance?.Pranks;
            if (pranks == null) return;
            foreach (var spot in pranks.Spots)
            {
                if (!spot.isArmed || spot.isCompleted) continue;
                if (GameManager.GetFloorIndex(spot.transform.position.y) != GameManager.GetFloorIndex(transform.position.y))
                    continue;
                if (Mathf.Abs(spot.transform.position.x - transform.position.x) <= 1.35f)
                {
                    pranks.TriggerPrankOnOmar(spot, this);
                    return;
                }
            }
        }

        // Plays the 1.35-second shabshab beat-up and flinch animation before notifying GameManager of the catch.
        private IEnumerator CatchSequence(PlayerController player)
        {
            isCatching = true;
            player.isBusy = true;
            player.CancelClickNavigation();
            rig?.SetMoving(false, false);

            // Lock Omar & Om Omar facing each other for 1.35s shabshab beat-up
            float dir = Mathf.Sign(player.transform.position.x - transform.position.x);
            if (dir == 0f) dir = 1f;
            transform.rotation = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);
            player.transform.rotation = Quaternion.Euler(0f, dir > 0f ? -90f : 90f, 0f);

            var playerRig = player.GetComponent<CharacterRig>();
            float t = 0f;
            float nextSlap = 0f;
            while (t < 1.35f)
            {
                t += Time.deltaTime;
                if (t >= nextSlap) { MediaManager.Instance?.PlayFoley("slap"); nextSlap += 0.42f; }
                rig?.PlayBeatUpPose(t);
                playerRig?.PlayHitFlinch(t);
                yield return null;
            }
            rig?.ResetPose();
            playerRig?.ResetPose();

            isCatching = false;
            state = AIState.Patrol;
            GameManager.Instance?.OnPlayerCaught();
        }
    }
}
