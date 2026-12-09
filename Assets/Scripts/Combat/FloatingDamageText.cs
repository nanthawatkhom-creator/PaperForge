using UnityEngine;

namespace PaperForge.Combat
{
    // quick floating damage numbers in world space
    public class FloatingDamageText : MonoBehaviour
    {
        private TextMesh textMesh;
        private float lifeTimer;
        private float maxLife = 0.68f;
        private Color startColor;

        private void Awake()
        {
            textMesh = gameObject.AddComponent<TextMesh>();
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.characterSize = 0.048f;
            textMesh.fontSize = 88;
            textMesh.fontStyle = FontStyle.Bold;

            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.sortingOrder = 40;
            }
        }

        public void Show(Vector3 pos, string message, Color color)
        {
            transform.position = pos + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);
            textMesh.text = message;
            startColor = color;
            textMesh.color = color;
            lifeTimer = maxLife;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            lifeTimer -= dt;
            transform.position += Vector3.up * (1.55f * dt);

            float alpha = Mathf.Clamp01(lifeTimer / maxLife);
            Color c = startColor;
            c.a = alpha;
            textMesh.color = c;

            if (lifeTimer <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
