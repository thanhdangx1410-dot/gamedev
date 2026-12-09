using UnityEngine;
using UnityEngine.InputSystem;

namespace ShooterGame
{
    public enum PlayerStance
    {
        Standing = 0,
        Crouching = 1
    }

    [RequireComponent(typeof(CharacterController))]
    public class PlayerShooterController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 6.2f;
        [SerializeField] private float sprintMultiplier = 1.45f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float turnSmoothSpeed = 16f;

        private CharacterController controller;
        private Animator animator;
        private Camera mainCam;
        private ThirdPersonShooterCamera camFollow;

        private GameObject characterModel;
        private GameObject rightWeaponHolder;
        private GameObject leftWeaponHolder;
        private Transform rightMuzzlePoint;
        private Transform leftMuzzlePoint;
        private bool isDualWielding;
        private bool useLeftNextShot;

        private Transform rightHandBone;
        private Transform leftHandBone;
        private PlayerStance currentStance = PlayerStance.Standing;
        private float crouchBlend;

        private WeaponInfo currentWeapon;
        private AuraInfo currentAura;

        private float maxHealth = 100f;
        private float currentHealth = 100f;
        private float maxArmor = 100f;
        private float currentArmor = 100f;

        private float verticalVelocity;
        private float nextFireTime;
        private float armorRegenTimer;
        private bool isDead;

        public bool IsDead => isDead;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float CurrentArmor => currentArmor;
        public float MaxArmor => maxArmor;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            gameObject.tag = "Player";
        }

        private void Start()
        {
            SnapToGround();

            mainCam = Camera.main;
            if (mainCam != null)
            {
                camFollow = mainCam.GetComponent<ThirdPersonShooterCamera>();
                if (camFollow != null) camFollow.SetTarget(transform);
            }

            SetupLoadout();
            AttachFlashlight();
            SyncHUD();
        }

        private void AttachFlashlight()
        {
            Transform lightParent = mainCam != null ? mainCam.transform : transform;
            if (lightParent.Find("PlayerFlashlight") != null) return;

            GameObject flashGo = new GameObject("PlayerFlashlight");
            flashGo.transform.SetParent(lightParent, false);
            flashGo.transform.localPosition = mainCam != null ? new Vector3(0.25f, -0.15f, 0.8f) : new Vector3(0.25f, 1.45f, 0.4f);
            flashGo.transform.localRotation = Quaternion.identity;

            Light spot = flashGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.96f, 0.86f, 1f);
            spot.intensity = 7.0f;
            spot.range = 36f;
            spot.spotAngle = 52f;
            spot.innerSpotAngle = 24f;
            spot.shadows = LightShadows.Soft;
        }

        private void SnapToGround()
        {
            Vector3 pos = transform.position;
            float groundY = pos.y;
            bool found = false;

            if (Physics.Raycast(new Vector3(pos.x, 120f, pos.z), Vector3.down, out RaycastHit hit, 240f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player"))
                {
                    groundY = hit.point.y;
                    found = true;
                }
            }

            if (!found && Terrain.activeTerrain != null)
            {
                groundY = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
                found = true;
            }

            if (!found) groundY = 0f;

            controller.enabled = false;
            transform.position = new Vector3(pos.x, groundY + 0.12f, pos.z);
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        private void SetupLoadout()
        {
            CharacterInfo charInfo = GameDataManager.Instance != null
                ? GameDataManager.Instance.GetSelectedCharacter()
                : GameDataManager.Characters[0];
            currentWeapon = GameDataManager.Instance != null
                ? GameDataManager.Instance.GetSelectedWeapon()
                : GameDataManager.Weapons[0];
            currentAura = GameDataManager.Instance != null
                ? GameDataManager.Instance.GetSelectedAura()
                : GameDataManager.Auras[0];

            maxHealth = 100f;
            maxArmor = 100f;
            if (currentAura.id == "red") maxHealth += 30f;
            if (currentAura.id == "green") maxArmor += 60f;
            currentHealth = maxHealth;
            currentArmor = maxArmor;

            GameObject charPrefab = Resources.Load<GameObject>(charInfo.resourcePath);
            if (charPrefab == null)
            {
                charPrefab = Resources.Load<GameObject>(GameDataManager.Characters[0].resourcePath);
            }

            if (charPrefab != null)
            {
                characterModel = Instantiate(charPrefab, transform);
                characterModel.SetActive(true);
                characterModel.transform.localPosition = Vector3.zero;
                characterModel.transform.localRotation = Quaternion.identity;
                characterModel.transform.localScale = Vector3.one;

                animator = characterModel.GetComponentInChildren<Animator>();
                if (animator == null) animator = characterModel.AddComponent<Animator>();
                animator.applyRootMotion = false;

                RuntimeAnimatorController animCtrl = Resources.Load<RuntimeAnimatorController>("Shooter/PlayerShooterController");
                if (animCtrl != null)
                {
                    animator.runtimeAnimatorController = animCtrl;
                }
                animator.SetInteger("WeaponType", currentWeapon.animStyle);
                animator.Update(0f);
            }

            AttachWeapon();
            AttachAura();
        }

        private void AttachWeapon()
        {
            GameObject weaponPrefab = Resources.Load<GameObject>(currentWeapon.resourcePath);
            if (weaponPrefab == null)
            {
                Debug.LogError($"[WeaponEquip] Failed to load weapon prefab at Resources/{currentWeapon.resourcePath}");
                return;
            }

            isDualWielding = currentWeapon.id == "pistol_r" || currentWeapon.id == "m1911";

            if (animator != null && animator.isHuman)
            {
                rightHandBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
                leftHandBone = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            if (rightHandBone == null)
            {
                rightHandBone = FindChildRecursive(transform, "RightHandProp");
                if (rightHandBone == null) rightHandBone = FindChildRecursive(transform, "RightHand");
            }
            if (rightHandBone == null) rightHandBone = transform;

            float targetLength = isDualWielding ? 0.40f : 0.95f;
            rightWeaponHolder = SpawnWeaponOnHand(weaponPrefab, rightHandBone, "WeaponHolder_R", targetLength, out rightMuzzlePoint);

            if (isDualWielding && leftHandBone != null)
            {
                leftWeaponHolder = SpawnWeaponOnHand(weaponPrefab, leftHandBone, "WeaponHolder_L", targetLength, out leftMuzzlePoint);
            }
        }

        private GameObject SpawnWeaponOnHand(GameObject weaponPrefab, Transform handBone, string holderName, float targetWorldLength, out Transform muzzle)
        {
            GameObject holder = new GameObject(holderName);
            holder.transform.SetParent(handBone, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            holder.transform.localScale = Vector3.one;

            GameObject weaponObj = Instantiate(weaponPrefab);
            weaponObj.SetActive(true);
            SetLayerRecursively(weaponObj, 0);
            weaponObj.transform.position = Vector3.zero;
            weaponObj.transform.rotation = Quaternion.identity;
            weaponObj.transform.localScale = Vector3.one;

            MeshRenderer[] mrs = weaponObj.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < mrs.Length; i++) mrs[i].enabled = true;
            SkinnedMeshRenderer[] smrs = weaponObj.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++) smrs[i].enabled = true;

            Collider[] weaponCols = weaponObj.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < weaponCols.Length; i++)
            {
                Destroy(weaponCols[i]);
            }

            Bounds trueWorldBounds = CalculateWorldRendererBounds(weaponObj);
            float maxExtent = Mathf.Max(trueWorldBounds.size.x, trueWorldBounds.size.y, trueWorldBounds.size.z);
            float desiredWorldScale = maxExtent > 0.0001f ? (targetWorldLength / maxExtent) : 1f;

            float handLossy = Mathf.Max(0.0001f, holder.transform.lossyScale.x);
            float localScaleFactor = desiredWorldScale / handLossy;

            weaponObj.transform.SetParent(holder.transform, false);
            weaponObj.transform.localPosition = new Vector3(0f, 0f, 0.06f / handLossy);
            weaponObj.transform.localRotation = trueWorldBounds.size.x >= trueWorldBounds.size.z && trueWorldBounds.size.x >= trueWorldBounds.size.y
                ? Quaternion.Euler(0f, -90f, 0f)
                : Quaternion.identity;
            weaponObj.transform.localScale = Vector3.one * localScaleFactor;

            GameObject muzzleGo = new GameObject("MuzzlePoint");
            muzzleGo.transform.SetParent(holder.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, 0.05f / handLossy, (targetWorldLength * 0.65f) / handLossy);
            muzzle = muzzleGo.transform;

            Bounds finalBounds = CalculateWorldRendererBounds(weaponObj);
            Debug.Log($"[WeaponEquip] {currentWeapon.displayName} ({holderName}) | Hand={handBone.name} | WorldPos={weaponObj.transform.position:F2} | BoundsSize={finalBounds.size:F3} | HandLossy={handLossy:F4}");

            return holder;
        }

        private Bounds CalculateWorldRendererBounds(GameObject root)
        {
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(root.transform.position, Vector3.one * 0.3f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private void LateUpdate()
        {
            if (isDead) return;
            if (ShooterGameManager.Instance != null && (ShooterGameManager.Instance.IsPaused || ShooterGameManager.Instance.IsGameOver))
            {
                return;
            }

            ApplyStanceProceduralPose();

            float pitchAngle = 0f;
            if (mainCam != null)
            {
                pitchAngle = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(mainCam.transform.forward.y, -0.6f, 0.6f)) * Mathf.Rad2Deg, -30f, 30f);
            }
            Quaternion weaponRot = transform.rotation * Quaternion.Euler(pitchAngle, 0f, 0f);

            if (rightWeaponHolder != null)
            {
                rightWeaponHolder.transform.rotation = weaponRot;
            }
            if (leftWeaponHolder != null)
            {
                leftWeaponHolder.transform.rotation = weaponRot;
            }
        }

        private void ApplyStanceProceduralPose()
        {
            if (characterModel == null || animator == null || !animator.isHuman) return;

            float targetCrouch = currentStance == PlayerStance.Crouching ? 1f : 0f;
            crouchBlend = Mathf.MoveTowards(crouchBlend, targetCrouch, Time.deltaTime * 8f);

            characterModel.transform.localPosition = Vector3.zero;
            characterModel.transform.localRotation = Quaternion.identity;

            if (crouchBlend > 0.01f)
            {
                RotateBoneLocal(HumanBodyBones.Spine, new Vector3(18f * crouchBlend, 0f, 0f));
                RotateBoneLocal(HumanBodyBones.Chest, new Vector3(10f * crouchBlend, 0f, 0f));
            }
        }

        private void RotateBoneLocal(HumanBodyBones boneId, Vector3 eulerDelta)
        {
            Transform b = animator.GetBoneTransform(boneId);
            if (b != null)
            {
                b.localRotation = b.localRotation * Quaternion.Euler(eulerDelta);
            }
        }

        private void AttachAura()
        {
            if (currentAura.color.a <= 0.01f) return;

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null) spriteShader = Shader.Find("Universal Render Pipeline/Unlit");

            GameObject aura = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            aura.name = "ShieldAura";
            Destroy(aura.GetComponent<Collider>());
            aura.transform.SetParent(transform, false);
            aura.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            aura.transform.localScale = Vector3.one * 2.0f;

            Renderer r = aura.GetComponent<Renderer>();
            if (r != null && spriteShader != null)
            {
                Material mat = new Material(spriteShader);
                Color c = new Color(currentAura.color.r, currentAura.color.g, currentAura.color.b, 0.22f);
                mat.color = c;
                r.material = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            GameObject ringGo = new GameObject("ShieldGroundRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            LineRenderer lr = ringGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 48;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.08f;
            if (spriteShader != null)
            {
                Material ringMat = new Material(spriteShader);
                Color ringCol = new Color(currentAura.color.r, currentAura.color.g, currentAura.color.b, 0.92f);
                ringMat.color = ringCol;
                lr.material = ringMat;
                lr.startColor = ringCol;
                lr.endColor = ringCol;
            }
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            const float radius = 1.05f;
            for (int i = 0; i < 48; i++)
            {
                float angle = (i / 48f) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
        }

        private Transform FindChildRecursive(Transform parent, string partialName)
        {
            foreach (Transform child in parent)
            {
                if (child.name.ToLowerInvariant().Contains(partialName.ToLowerInvariant()))
                    return child;
                Transform found = FindChildRecursive(child, partialName);
                if (found != null) return found;
            }
            return null;
        }

        private void Update()
        {
            if (isDead) return;
            if (ShooterGameManager.Instance != null && (ShooterGameManager.Instance.IsPaused || ShooterGameManager.Instance.IsGameOver))
            {
                return;
            }

            if (transform.position.y < -5f)
            {
                SnapToGround();
            }

            HandleStanceInput();
            HandleMovement();
            HandleShooting();
            HandleAuraPassives();
        }

        private void HandleStanceInput()
        {
            bool zPressed = Keyboard.current != null ? Keyboard.current.zKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.Z);

            if (zPressed)
            {
                if (currentStance == PlayerStance.Crouching) TryStandUp();
                else SetStance(PlayerStance.Crouching);
            }

            float targetH = currentStance == PlayerStance.Standing ? 1.8f : 1.25f;
            float targetCy = targetH * 0.5f;
            controller.height = Mathf.Lerp(controller.height, targetH, Time.deltaTime * 10f);
            controller.center = new Vector3(0f, Mathf.Lerp(controller.center.y, targetCy, Time.deltaTime * 10f), 0f);
        }

        private void TryStandUp()
        {
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            if (Physics.SphereCast(origin, 0.3f, Vector3.up, out RaycastHit hit, 1.15f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player"))
                {
                    return;
                }
            }
            SetStance(PlayerStance.Standing);
        }

        private void SetStance(PlayerStance stance)
        {
            currentStance = stance;
            if (camFollow != null)
            {
                float camH = stance == PlayerStance.Standing ? 1.55f : 1.12f;
                camFollow.SetStanceHeight(camH);
            }
        }

        private void HandleMovement()
        {
            Vector2 moveInput = ReadMoveInput();
            bool jumpPressed = ReadJumpPressed();
            bool sprinting = ReadSprintHeld();

            Vector3 camForward = mainCam != null ? mainCam.transform.forward : Vector3.forward;
            Vector3 camRight = mainCam != null ? mainCam.transform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 moveDir = camForward * moveInput.y + camRight * moveInput.x;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            float stanceSpeedMult = currentStance == PlayerStance.Standing ? 1.0f : 0.62f;
            float targetSpeed = moveSpeed * stanceSpeedMult * (sprinting && currentStance == PlayerStance.Standing && moveInput.y > 0.1f ? sprintMultiplier : 1.0f);

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            if (controller.isGrounded && jumpPressed)
            {
                if (currentStance == PlayerStance.Crouching) SetStance(PlayerStance.Standing);
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 totalVel = moveDir * targetSpeed + Vector3.up * verticalVelocity;
            controller.Move(totalVel * Time.deltaTime);

            Vector3 aimForward = camForward;
            if (aimForward.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(aimForward);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSmoothSpeed);
            }

            if (animator != null)
            {
                Vector3 localMove = transform.InverseTransformDirection(moveDir);
                float animScale = sprinting && moveInput.y > 0.1f ? 1.25f : 1.0f;
                animator.SetFloat("MoveX", localMove.x * animScale, 0.09f, Time.deltaTime);
                animator.SetFloat("MoveY", localMove.z * animScale, 0.09f, Time.deltaTime);
                animator.SetFloat("Speed", moveDir.magnitude * targetSpeed, 0.09f, Time.deltaTime);
                animator.SetBool("IsGrounded", controller.isGrounded);
            }
        }

        private void HandleShooting()
        {
            bool fireHeld = ReadFireHeld();
            if (!fireHeld) return;

            float rateMultiplier = currentAura.id == "orange" ? 0.85f : 1.0f;
            if (Time.time < nextFireTime) return;
            nextFireTime = Time.time + currentWeapon.fireRate * rateMultiplier;

            FireWeapon();
        }

        private void FireWeapon()
        {
            Transform activeMuzzle = rightMuzzlePoint;
            if (isDualWielding && leftMuzzlePoint != null)
            {
                activeMuzzle = useLeftNextShot ? leftMuzzlePoint : rightMuzzlePoint;
                useLeftNextShot = !useLeftNextShot;
            }

            Vector3 muzzleOrigin = activeMuzzle != null
                ? activeMuzzle.position
                : (transform.position + Vector3.up * 1.4f + transform.forward * 0.6f);

            Ray centerRay = mainCam != null
                ? mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : new Ray(muzzleOrigin, transform.forward);

            bool hitAnyEnemy = false;
            int pellets = Mathf.Max(1, currentWeapon.pellets);

            float stanceSpreadMult = currentStance == PlayerStance.Standing ? 1.0f : 0.72f;
            for (int i = 0; i < pellets; i++)
            {
                Quaternion spreadRot = Quaternion.Euler(
                    Random.Range(-currentWeapon.spread * stanceSpreadMult, currentWeapon.spread * stanceSpreadMult),
                    Random.Range(-currentWeapon.spread * stanceSpreadMult, currentWeapon.spread * stanceSpreadMult),
                    0f
                );
                Vector3 shotDir = spreadRot * centerRay.direction;

                if (Physics.Raycast(centerRay.origin, shotDir, out RaycastHit hit, currentWeapon.range + 15f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.CompareTag("Player"))
                    {
                        EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                        if (enemy != null)
                        {
                            enemy.TakeDamage(currentWeapon.damage, shotDir);
                            hitAnyEnemy = true;
                            SpawnHitSpark(hit.point, hit.normal, true);
                        }
                        else
                        {
                            SpawnHitSpark(hit.point, hit.normal, false);
                        }
                    }
                }
            }

            if (hitAnyEnemy)
            {
                if (ShooterHUD.Instance != null) ShooterHUD.Instance.TriggerHitmarker();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayHitmarker();
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayGunshot(currentWeapon.id);
            SpawnMuzzleFlash(muzzleOrigin, activeMuzzle != null ? activeMuzzle.rotation : transform.rotation);
            if (camFollow != null)
            {
                camFollow.AddRecoil(0.55f);
            }
            if (animator != null)
            {
                animator.SetTrigger("Shoot");
            }
        }

        private void SpawnHitSpark(Vector3 pos, Vector3 normal, bool isEnemy)
        {
            string vfxPath = isEnemy ? "Shooter/VFX/VFX_ImpactEnemy" : "Shooter/VFX/VFX_ImpactEnv";
            GameObject impactPrefab = Resources.Load<GameObject>(vfxPath);
            if (impactPrefab != null)
            {
                GameObject fx = Instantiate(impactPrefab, pos + normal * 0.02f, Quaternion.LookRotation(normal));
                Destroy(fx, 1.5f);
                return;
            }

            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "HitSpark";
            Destroy(spark.GetComponent<Collider>());
            spark.transform.position = pos + normal * 0.04f;
            spark.transform.localScale = Vector3.one * (isEnemy ? 0.22f : 0.13f);
            Renderer r = spark.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
                Material mat = new Material(s);
                mat.color = isEnemy ? new Color(1f, 0.2f, 0.12f, 1f) : new Color(1f, 0.85f, 0.35f, 1f);
                r.material = mat;
            }
            Destroy(spark, 0.08f);
        }

        private void SpawnMuzzleFlash(Vector3 pos, Quaternion rot)
        {
            GameObject mfPrefab = Resources.Load<GameObject>("Shooter/VFX/VFX_MuzzleFlash");
            if (mfPrefab != null)
            {
                GameObject mf = Instantiate(mfPrefab, pos, rot);
                mf.transform.localScale = Vector3.one * 0.45f;
                Light mfLight = mf.AddComponent<Light>();
                mfLight.type = LightType.Point;
                mfLight.color = new Color(1f, 0.78f, 0.3f, 1f);
                mfLight.intensity = 4.5f;
                mfLight.range = 8f;
                Destroy(mf, 0.15f);
                return;
            }

            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "MuzzleFlash";
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = pos;
            flash.transform.localScale = Vector3.one * 0.25f;
            Renderer r = flash.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
                Material m = new Material(s);
                m.color = new Color(1f, 0.85f, 0.25f, 1f);
                r.material = m;
            }
            Light flashLight = flash.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.78f, 0.3f, 1f);
            flashLight.intensity = 4.5f;
            flashLight.range = 8f;
            Destroy(flash, 0.05f);
        }

        private void HandleAuraPassives()
        {
            if (currentAura.id == "orange" && currentArmor < maxArmor)
            {
                armorRegenTimer += Time.deltaTime;
                if (armorRegenTimer >= 1.0f)
                {
                    armorRegenTimer = 0f;
                    currentArmor = Mathf.Min(maxArmor, currentArmor + 3f);
                    SyncHUD();
                }
            }
        }

        public void TakeDamage(float rawDamage)
        {
            if (isDead) return;

            float dmg = rawDamage;
            if (currentAura.id == "blue")
            {
                dmg *= 0.8f;
            }

            if (currentArmor > 0f)
            {
                float absorbed = Mathf.Min(currentArmor, dmg);
                currentArmor -= absorbed;
                dmg -= absorbed;
            }

            if (dmg > 0f)
            {
                currentHealth = Mathf.Max(0f, currentHealth - dmg);
            }

            SyncHUD();

            if (ShooterHUD.Instance != null)
            {
                ShooterHUD.Instance.TriggerDamageFlash();
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            isDead = true;
            if (animator != null)
            {
                animator.SetBool("IsDead", true);
                animator.SetTrigger("Death");
            }
            if (ShooterGameManager.Instance != null)
            {
                ShooterGameManager.Instance.TriggerGameOver();
            }
        }

        private void SyncHUD()
        {
            if (ShooterHUD.Instance != null)
            {
                ShooterHUD.Instance.UpdateVitals(currentHealth, maxHealth, currentArmor, maxArmor);
                ShooterHUD.Instance.UpdateWeaponName(currentWeapon.displayName);
            }
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 v = Vector2.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) v.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) v.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) v.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) v.x -= 1f;
                return v;
            }
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        }

        private bool ReadJumpPressed()
        {
            if (Keyboard.current != null)
            {
                return Keyboard.current.spaceKey.wasPressedThisFrame;
            }
            return Input.GetButtonDown("Jump");
        }

        private bool ReadSprintHeld()
        {
            if (Keyboard.current != null)
            {
                return Keyboard.current.leftShiftKey.isPressed;
            }
            return Input.GetKey(KeyCode.LeftShift);
        }

        private bool ReadFireHeld()
        {
            if (Mouse.current != null)
            {
                return Mouse.current.leftButton.isPressed;
            }
            return Input.GetMouseButton(0);
        }
    }
}
