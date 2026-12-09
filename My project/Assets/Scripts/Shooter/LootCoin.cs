using UnityEngine;

namespace ShooterGame
{
    public class LootCoin : MonoBehaviour
    {
        [SerializeField] private int coinValue = 10;
        [SerializeField] private float rotateSpeed = 160f;
        [SerializeField] private float magnetRadius = 5.0f;
        [SerializeField] private float magnetSpeed = 14.0f;
        [SerializeField] private float pickupDistance = 1.1f;

        private Transform playerTransform;
        private float startY;
        private float bobOffset;
        private bool collected;

        public void SetCoinValue(int value)
        {
            coinValue = Mathf.Max(1, value);
        }

        public void CollectOnGameOver()
        {
            if (collected) return;
            collected = true;
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.AddCoins(coinValue);
            }
            if (ShooterGameManager.Instance != null)
            {
                ShooterGameManager.Instance.RegisterCoinsEarned(coinValue);
            }
            Destroy(gameObject);
        }

        private void Start()
        {
            startY = transform.position.y;
            bobOffset = Random.Range(0f, Mathf.PI * 2f);
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        private void Update()
        {
            if (collected) return;

            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            if (playerTransform != null)
            {
                Vector3 targetPos = playerTransform.position + Vector3.up * 0.9f;
                float dist = Vector3.Distance(transform.position, targetPos);
                if (dist <= pickupDistance)
                {
                    Collect();
                    return;
                }
                if (dist <= magnetRadius)
                {
                    transform.position = Vector3.MoveTowards(transform.position, targetPos, magnetSpeed * Time.deltaTime);
                    return;
                }
            }

            Vector3 pos = transform.position;
            pos.y = startY + Mathf.Sin(Time.time * 3.2f + bobOffset) * 0.12f;
            transform.position = pos;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            if (other.CompareTag("Player"))
            {
                Collect();
            }
        }

        private void Collect()
        {
            collected = true;
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.AddCoins(coinValue);
            }
            if (ShooterGameManager.Instance != null)
            {
                ShooterGameManager.Instance.RegisterCoinsEarned(coinValue);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCoinPickup();
            }
            Destroy(gameObject);
        }
    }
}
