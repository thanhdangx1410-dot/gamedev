using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class CharacterVisual : MonoBehaviour
{
    [Header("Human Animations")]
    public AnimationClip runClip;
    public AnimationClip idleClip;
    public AnimationClip jumpClip;
    public float groundCheckY = 1.2f;
    public float footSoleOffset = 0.085f;

    [Header("Shield Aura")]
    public float shieldRadius = 1.9f;

    private Animator animator;
    private Transform humanModelRoot;
    private Transform leftFootBone;
    private Transform rightFootBone;
    private Collider playerCollider;
    private PlayableGraph playableGraph;
    private AnimationMixerPlayable mixer;
    private GameObject shieldSphere;
    private Material shieldMaterial;
    private PlayerMovement playerMovement;
    private bool graphInitialized;
    private int currentState = -1;

    void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerCollider = GetComponent<Collider>();

        MeshRenderer rootRenderer = GetComponent<MeshRenderer>();
        if (rootRenderer != null)
        {
            rootRenderer.enabled = false;
        }

        StripChildColliders();
        BuildShieldAura();
        animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            humanModelRoot = animator.transform;
            leftFootBone = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFootBone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
    }

    void Start()
    {
        InitAnimationGraph();
        SyncSkinMaterial();
    }

    void Update()
    {
        if (shieldSphere != null && shieldSphere.activeSelf)
        {
            shieldSphere.transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.Self);
        }

        if (!graphInitialized) return;

        bool isGameOver = GameManager.Instance != null && GameManager.Instance.isGameOver;
        if (isGameOver || Time.timeScale <= 0f)
        {
            SetAnimationState(1);
            return;
        }

        if (transform.position.y > groundCheckY && jumpClip != null)
        {
            SetAnimationState(2);
        }
        else if (playerMovement != null && !playerMovement.IsMoving)
        {
            SetAnimationState(1);
        }
        else
        {
            SetAnimationState(0);
        }
    }

    void LateUpdate()
    {
        if (humanModelRoot == null || playerCollider == null) return;
        if (transform.position.y > groundCheckY) return;

        if (leftFootBone != null && rightFootBone != null)
        {
            float lowestFootY = Mathf.Min(leftFootBone.position.y, rightFootBone.position.y);
            float targetBottomY = playerCollider.bounds.min.y;
            float diffY = targetBottomY - (lowestFootY - footSoleOffset);
            Vector3 localPos = humanModelRoot.localPosition;
            localPos.y = Mathf.Clamp(localPos.y + diffY, -1.2f, 0.2f);
            humanModelRoot.localPosition = localPos;
        }
    }

    void InitAnimationGraph()
    {
        if (animator == null) return;
        if (runClip == null && idleClip == null && jumpClip == null) return;

        playableGraph = PlayableGraph.Create("PlayerHumanAnimation");
        playableGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        AnimationPlayableOutput output = AnimationPlayableOutput.Create(playableGraph, "Animation", animator);
        mixer = AnimationMixerPlayable.Create(playableGraph, 3);
        output.SetSourcePlayable(mixer);

        ConnectClip(runClip, 0);
        ConnectClip(idleClip != null ? idleClip : runClip, 1);
        ConnectClip(jumpClip != null ? jumpClip : runClip, 2);

        SetAnimationState(1);
        playableGraph.Play();
        graphInitialized = true;
    }

    void ConnectClip(AnimationClip clip, int index)
    {
        if (clip == null) return;
        AnimationClipPlayable clipPlayable = AnimationClipPlayable.Create(playableGraph, clip);
        clipPlayable.SetApplyFootIK(false);
        playableGraph.Connect(clipPlayable, 0, mixer, index);
        mixer.SetInputWeight(index, index == 1 ? 1f : 0f);
    }

    void SetAnimationState(int state)
    {
        if (currentState == state || !mixer.IsValid()) return;
        currentState = state;

        for (int i = 0; i < 3; i++)
        {
            mixer.SetInputWeight(i, i == state ? 1f : 0f);
        }

        if (state == 2)
        {
            mixer.GetInput(2).SetTime(0);
        }
    }

    public void SetShieldColor(int skinIndex)
    {
        if (shieldSphere == null || shieldMaterial == null) return;

        if (skinIndex < 0)
        {
            shieldSphere.SetActive(false);
            return;
        }

        Color auraColor;
        if (skinIndex == 0) auraColor = new Color(1f, 0.2f, 0.2f, 0.3f);
        else if (skinIndex == 1) auraColor = new Color(0.2f, 0.65f, 1f, 0.32f);
        else if (skinIndex == 2) auraColor = new Color(1f, 0.55f, 0.12f, 0.3f);
        else auraColor = new Color(0.2f, 0.95f, 0.35f, 0.3f);

        shieldMaterial.color = auraColor;
        if (shieldMaterial.HasProperty("_BaseColor"))
        {
            shieldMaterial.SetColor("_BaseColor", auraColor);
        }
        if (shieldMaterial.HasProperty("_EmissionColor"))
        {
            shieldMaterial.EnableKeyword("_EMISSION");
            shieldMaterial.SetColor("_EmissionColor", new Color(auraColor.r, auraColor.g, auraColor.b, 1f) * 0.6f);
        }

        shieldSphere.SetActive(true);
    }

    public void SyncSkinMaterial()
    {
        if (SkinManager.Instance != null)
        {
            SetShieldColor(SkinManager.Instance.GetSelectedSkin());
        }
    }

    void BuildShieldAura()
    {
        shieldSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shieldSphere.name = "ShieldAura";
        shieldSphere.transform.SetParent(transform, false);
        shieldSphere.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        shieldSphere.transform.localScale = Vector3.one * shieldRadius;

        Collider col = shieldSphere.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        shieldMaterial = new Material(shader);
        if (shieldMaterial.HasProperty("_Surface"))
        {
            shieldMaterial.SetFloat("_Surface", 1f);
            shieldMaterial.SetFloat("_Blend", 0f);
            shieldMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            shieldMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            shieldMaterial.SetFloat("_ZWrite", 0f);
            shieldMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shieldMaterial.renderQueue = 3000;
        }

        MeshRenderer mr = shieldSphere.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = shieldMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        shieldSphere.SetActive(false);
    }

    void StripChildColliders()
    {
        Collider[] childCols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < childCols.Length; i++)
        {
            if (childCols[i].gameObject != gameObject)
            {
                Destroy(childCols[i]);
            }
        }
    }

    void OnDestroy()
    {
        if (playableGraph.IsValid())
        {
            playableGraph.Destroy();
        }
    }
}
