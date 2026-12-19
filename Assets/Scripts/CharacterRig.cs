using UnityEngine;

namespace OmarFromHell
{
    public class CharacterRig : MonoBehaviour
    {
        private Transform visualRoot;
        private Transform leftArm;
        private Transform rightArm;
        private GameObject shabshab;
        private Vector3 baseLocalPos;
        private bool isMoving;
        private bool isRunning;

        private void Awake()
        {
            visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
            baseLocalPos = visualRoot.localPosition;
            BuildActionArms();
        }

        private void BuildActionArms()
        {
            bool isEnemy = name.Contains("OmarFarag");
            float shoulderY = isEnemy ? 0.92f : 1.18f;
            Color sleeveCol = isEnemy ? new Color(0.86f, 0.24f, 0.24f) : new Color(0.16f, 0.16f, 0.18f);

            leftArm = CreateArm("LeftActionArm", new Vector3(-0.24f, shoulderY, 0.12f), sleeveCol);
            rightArm = CreateArm("RightActionArm", new Vector3(0.24f, shoulderY, 0.12f), sleeveCol);

            if (isEnemy)
            {
                shabshab = new GameObject("Shabshab");
                shabshab.transform.SetParent(rightArm, false);
                shabshab.transform.localPosition = new Vector3(0f, 0f, 0.56f);
                shabshab.transform.localRotation = Quaternion.Euler(75f, 0f, 0f);

                MakePart("Sole", PrimitiveType.Cube, shabshab.transform, Vector3.zero, new Vector3(0.18f, 0.06f, 0.44f), new Color(0.16f, 0.65f, 0.92f));
                MakePart("Strap", PrimitiveType.Cube, shabshab.transform, new Vector3(0f, 0.045f, 0.03f), new Vector3(0.19f, 0.05f, 0.13f), Color.white);
            }

            leftArm.gameObject.SetActive(false);
            rightArm.gameObject.SetActive(false);
        }

        private Transform CreateArm(string armName, Vector3 localPos, Color sleeveCol)
        {
            var pivot = new GameObject(armName).transform;
            pivot.SetParent(visualRoot, false);
            pivot.localPosition = localPos;

            Color skinCol = new Color(0.92f, 0.72f, 0.58f);
            var sleeve = MakePart("Sleeve", PrimitiveType.Capsule, pivot, new Vector3(0f, 0f, 0.18f), new Vector3(0.11f, 0.18f, 0.11f), sleeveCol);
            sleeve.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var forearm = MakePart("Forearm", PrimitiveType.Capsule, pivot, new Vector3(0f, 0f, 0.40f), new Vector3(0.085f, 0.15f, 0.085f), skinCol);
            forearm.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MakePart("Hand", PrimitiveType.Sphere, pivot, new Vector3(0f, 0f, 0.54f), Vector3.one * 0.12f, skinCol);
            return pivot;
        }

        private static Transform MakePart(string partName, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = partName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
            return go.transform;
        }

        public void SetMoving(bool moving, bool running)
        {
            isMoving = moving;
            isRunning = running;
        }

        private void LateUpdate()
        {
            if (!isMoving) return;
            float freq = isRunning ? 14f : 9f;
            float bob = Mathf.Abs(Mathf.Sin(Time.time * freq)) * (isRunning ? 0.09f : 0.05f);
            visualRoot.localPosition = baseLocalPos + Vector3.up * bob;
            float swing = Mathf.Sin(Time.time * freq) * 25f;
            leftArm.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        }

        public void PlaySetupPose(float t)
        {
            visualRoot.localPosition = baseLocalPos + Vector3.down * 0.22f;
            visualRoot.localRotation = Quaternion.Euler(22f, 0f, 0f);
            float reach = Mathf.Sin(t * 10f) * 18f;
            leftArm.localRotation = Quaternion.Euler(-55f + reach, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(-55f - reach, 0f, 0f);
        }

        public void PlayReactionPose(float t, bool sidewaysFall)
        {
            if (sidewaysFall)
            {
                float roll = Mathf.SmoothStep(0f, 82f, Mathf.Clamp01(t / 0.5f));
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, roll);
                visualRoot.localPosition = baseLocalPos + Vector3.down * (roll / 82f * 0.28f);
            }
            else
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.35f;
                visualRoot.localPosition = baseLocalPos + Vector3.up * hop;
                visualRoot.localRotation = Quaternion.Euler(-15f, 0f, Mathf.Sin(t * 14f) * 12f);
            }
            leftArm.localRotation = Quaternion.Euler(-120f, 0f, -20f);
            rightArm.localRotation = Quaternion.Euler(-120f, 0f, 20f);
        }

        public void PlayBeatUpPose(float t)
        {
            leftArm.gameObject.SetActive(true);
            rightArm.gameObject.SetActive(true);
            float swing = Mathf.Sin(t * 20f);
            visualRoot.localRotation = Quaternion.Euler(10f + swing * 10f, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(-55f + swing * 65f, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-18f + swing * 12f, 0f, 0f);
        }

        public void PlayHitFlinch(float t)
        {
            leftArm.gameObject.SetActive(true);
            rightArm.gameObject.SetActive(true);
            float recoil = Mathf.Abs(Mathf.Sin(t * 20f));
            visualRoot.localRotation = Quaternion.Euler(-14f * recoil, 0f, Mathf.Sin(t * 32f) * 10f);
            leftArm.localRotation = Quaternion.Euler(-70f - recoil * 20f, 18f, 0f);
            rightArm.localRotation = Quaternion.Euler(-70f - recoil * 20f, -18f, 0f);
        }

        public void ResetPose()
        {
            leftArm.gameObject.SetActive(false);
            rightArm.gameObject.SetActive(false);
            visualRoot.localPosition = baseLocalPos;
            visualRoot.localRotation = Quaternion.identity;
            leftArm.localRotation = Quaternion.identity;
            rightArm.localRotation = Quaternion.identity;
        }
    }

    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothSpeed = 6f;

        private float baseDist;
        private float zoomOffset;
        private float orbitYaw;
        private float orbitPitch;
        private Vector3? focusTarget;
        private float focusTimer;
        private float shakeMagnitude;

        private void Awake() => baseDist = Mathf.Abs(transform.position.z);

        public void TriggerFocusAndShake(Vector3 worldPos, float duration, float shake)
        {
            focusTarget = worldPos;
            focusTimer = duration;
            shakeMagnitude = shake;
        }

        private void LateUpdate()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f) zoomOffset = Mathf.Clamp(zoomOffset + scroll * 8f, -5f, 6f);
            if (Input.GetMouseButton(1))
            {
                orbitYaw = Mathf.Clamp(orbitYaw + Input.GetAxis("Mouse X") * 3.5f, -45f, 45f);
                orbitPitch = Mathf.Clamp(orbitPitch - Input.GetAxis("Mouse Y") * 2.5f, -12f, 28f);
            }
            if (Input.GetKeyDown(KeyCode.R)) { zoomOffset = 0f; orbitYaw = 0f; orbitPitch = 0f; }

            Vector3 pivot = new Vector3(transform.position.x, transform.position.y, 0f);
            float dist = Mathf.Clamp(baseDist - zoomOffset, 6f, 22f);
            Quaternion orbit = Quaternion.Euler(orbitPitch, orbitYaw, 0f);

            if (focusTimer > 0f && focusTarget.HasValue)
            {
                focusTimer -= Time.deltaTime;
                pivot = new Vector3(focusTarget.Value.x, focusTarget.Value.y + 1.2f, 0f);
                dist = Mathf.Max(6f, baseDist - 2.5f);
                orbit = Quaternion.identity;
                if (focusTimer <= 0f) focusTarget = null;
            }
            else if (target != null)
            {
                pivot = new Vector3(Mathf.Clamp(target.position.x, -7.5f, 7.5f), Mathf.Clamp(target.position.y + 1.5f, -1.5f, 9.5f), 0f);
            }

            Vector3 desired = pivot + orbit * new Vector3(0f, 0f, -dist);
            Vector3 next = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
            if (focusTimer > 0f && shakeMagnitude > 0f)
                next += (Vector3)Random.insideUnitCircle * shakeMagnitude * (focusTimer * 0.5f);

            transform.position = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(pivot - next), smoothSpeed * Time.deltaTime);
        }
    }
}
