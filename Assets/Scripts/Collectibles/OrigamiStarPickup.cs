using UnityEngine;
using PaperForge.Core;
using PaperForge.Entities;
using PaperForge.Interfaces;
using PaperForge.Visuals;

namespace PaperForge.Collectibles
{
    // xp star & heart pickup that pulls toward player when close
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class OrigamiStarPickup : MonoBehaviour, ICollectible
    {
        private PaperForgeGameManager manager;
        private SketcherPlayer targetPlayer;
        private int xpAmount = 14;
        private float bobPhase;
        private bool isHeartMode;

        public void Spawn(PaperForgeGameManager gameManager, SketcherPlayer player, Vector3 pos, int xp, bool heartPickup = false)
        {
            manager = gameManager;
            targetPlayer = player;
            xpAmount = xp;
            isHeartMode = heartPickup;
            transform.position = pos;
            bobPhase = Random.Range(0f, Mathf.PI * 2f);

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && manager.Assets != null)
            {
                sr.sprite = isHeartMode ? manager.Assets.heartFullSprite : manager.Assets.origamiStarSprite;
            }
            transform.localScale = Vector3.one * (isHeartMode ? 0.50f : 0.44f);
        }

        private void Update()
        {
            if (manager == null || !manager.IsPlaying || targetPlayer == null || targetPlayer.IsDead) return;

            bobPhase += Time.deltaTime * 5f;
            float dist = Vector2.Distance(transform.position, targetPlayer.transform.position);
            if (dist < 3.4f)
            {
                Vector3 dir = (targetPlayer.transform.position - transform.position).normalized;
                transform.position += dir * (8.8f * Time.deltaTime);
            }
            else
            {
                transform.position += Vector3.up * (Mathf.Sin(bobPhase) * 0.22f * Time.deltaTime);
            }

            if (dist < 0.72f)
            {
                Collect(targetPlayer);
            }
        }

        public void Collect(SketcherPlayer player)
        {
            if (isHeartMode)
            {
                player.Heal(25);
                manager.SpawnFloatingText(player.transform.position + Vector3.up * 0.9f, "+25 HP", new Color(0.18f, 0.65f, 0.28f));
            }
            else
            {
                player.AddXP(xpAmount);
            }
            ProceduralSfx.Instance?.PlayPickup();
            manager.ReturnPickup(this);
        }
    }
}
