using UnityEngine;

public class PlayerCollision : MonoBehaviour
{
    [Header("Settings")]
    public int coinValue = 10;

    private bool isDead = false;

    void OnCollisionEnter(Collision collision)
    {
        CheckObstacleHit(collision.gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.transform.IsChildOf(transform)) return;

        if (other.CompareTag("Coin") || other.name.ToLower().Contains("coin"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(coinValue);
            }

            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.AddTotalCoins(1);
            }

            if (PlayerFeedback.Instance != null)
            {
                PlayerFeedback.Instance.ShowCoinPopup(other.transform.position, coinValue);
            }

            Destroy(other.gameObject);
            return;
        }

        CheckObstacleHit(other.gameObject);
    }

    void CheckObstacleHit(GameObject obj)
    {
        if (isDead) return;
        if (obj.transform.IsChildOf(transform)) return;

        string lowerName = obj.name.ToLower();
        if (lowerName == "ground" || lowerName.StartsWith("curb") || lowerName.StartsWith("sidewalk") || lowerName.StartsWith("grass"))
        {
            return;
        }

        if (obj.CompareTag("Obstacle") || lowerName.Contains("obstacle"))
        {
            PlayerStats stats = GetComponent<PlayerStats>();
            if (stats != null)
            {
                if (stats.TryAbsorbObstacleWithBlueShield())
                {
                    if (PlayerFeedback.Instance != null)
                    {
                        PlayerFeedback.Instance.ShowCoinPopup(obj.transform.position, 0);
                    }
                    Destroy(obj);
                    return;
                }

                bool died = stats.TakeObstacleDamage();
                if (PlayerFeedback.Instance != null)
                {
                    PlayerFeedback.Instance.TriggerHitFeedback();
                }

                if (!died)
                {
                    return;
                }
            }

            isDead = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver();
            }
        }
    }
}
