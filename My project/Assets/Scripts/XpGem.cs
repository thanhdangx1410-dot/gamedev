using UnityEngine;

public class XpGem : MonoBehaviour
{
    [Header("XP Settings")]
    public int xpValue = 10;
    public float magnetSpeed = 12f;
    public float pickupDistance = 0.4f;

    [Header("Visual")]
    public float rotateSpeed = 120f;

    private Transform player;
    private PlayerExperience playerExperience;
    private bool collected;

    void Start()
    {
        FindPlayerReference();
    }

    void Update()
    {
        if (collected) return;

        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);

        if (player == null || playerExperience == null)
        {
            FindPlayerReference();
            if (player == null) return;
        }

        float range = playerExperience != null ? playerExperience.pickupRange : 3.5f;
        Vector3 targetPos = player.position;
        float distance = Vector3.Distance(transform.position, targetPos);

        if (distance <= pickupDistance)
        {
            Collect();
            return;
        }

        if (distance <= range)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, magnetSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, targetPos) <= pickupDistance)
            {
                Collect();
            }
        }
    }

    void FindPlayerReference()
    {
        if (playerExperience == null)
        {
            playerExperience = Object.FindAnyObjectByType<PlayerExperience>();
        }

        if (playerExperience != null)
        {
            player = playerExperience.transform;
            return;
        }

        if (player == null)
        {
            PlayerMovement pm = Object.FindAnyObjectByType<PlayerMovement>();
            if (pm != null)
            {
                player = pm.transform;
                playerExperience = pm.GetComponent<PlayerExperience>();
            }
        }
    }

    void Collect()
    {
        if (collected) return;
        collected = true;

        if (playerExperience != null)
        {
            playerExperience.AddXP(xpValue);
        }

        if (PlayerFeedback.Instance != null)
        {
            PlayerFeedback.Instance.ShowCoinPopup(transform.position, xpValue);
        }

        Destroy(gameObject);
    }
}
