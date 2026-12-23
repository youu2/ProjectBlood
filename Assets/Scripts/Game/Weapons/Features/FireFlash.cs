using System.Collections;
using QFramework;
using UnityEngine;

namespace ProjectBlood
{
    public class FireFlash
    {
        static int sequence;
        public void Flash(Vector2 position, Vector2 direction, float duration = 0.1f)
        {
            var player = Player.player1;
            if (!player || !player.FireFlash) return;
            player.FireFlash.Position2D(position);
            bool sidearm = player.currentWeapon == player.DE;
            if (player.TryGetComponent<ReclaimerPresentation>(out var visual))
                visual.SetMuzzle(sidearm);
            player.FireFlash.transform.right = sidearm && player.FireFlash.transform.lossyScale.x < 0
                ? -direction : direction;
            player.FireFlash.Show();
            int token = ++sequence;
            player.StartCoroutine(HideFlashAfterFrames(player, duration, token));

        }
        private IEnumerator HideFlashAfterFrames(Player player, float duration, int token)
        {
            yield return new WaitForSeconds(duration);
            if (token == sequence && player && player.FireFlash) player.FireFlash.Hide();
        }
    }
}
