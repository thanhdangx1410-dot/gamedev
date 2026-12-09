using UnityEngine;

namespace ShooterGame
{
    public class BulletProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 60f;
        [SerializeField] private float lifeTime = 2.0f;

        private float damage = 25f;
        private bool hasHit;

        public void Initialize(float bulletDamage, float maxRange)
        {
            damage = bulletDamage;
            if (maxRange > 1f)
            {
                lifeTime = Mathf.Clamp(maxRange / speed, 0.3f, 3f);
            }
            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            if (hasHit) return;
            float step = speed * Time.deltaTime;
            if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, step + 0.15f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player"))
                {
                    HandleHit(hit.collider, hit.point, hit.normal);
                    return;
                }
            }
            transform.position += transform.forward * step;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasHit) return;
            if (other.isTrigger) return;
            if (other.CompareTag("Player")) return;
            HandleHit(other, transform.position, -transform.forward);
        }

        private void HandleHit(Collider target, Vector3 hitPoint, Vector3 hitNormal)
        {
            hasHit = true;
            EnemyHealth enemyHealth = target.GetComponentInParent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(damage, transform.forward);
            }
            SpawnHitSpark(hitPoint, hitNormal, enemyHealth != null);
            Destroy(gameObject);
        }

        private void SpawnHitSpark(Vector3 pos, Vector3 normal, bool isEnemy)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "HitSpark";
            Destroy(spark.GetComponent<Collider>());
            spark.transform.position = pos + normal * 0.05f;
            spark.transform.localScale = Vector3.one * (isEnemy ? 0.25f : 0.14f);
            Renderer r = spark.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
                Material mat = new Material(s);
                mat.color = isEnemy ? new Color(1f, 0.25f, 0.15f, 1f) : new Color(1f, 0.85f, 0.3f, 1f);
                r.material = mat;
            }
            Destroy(spark, 0.1f);
        }
    }
}
