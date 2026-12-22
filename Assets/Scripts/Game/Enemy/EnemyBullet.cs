using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProjectBlood;
using QFramework;

public class EnemyBullet : MonoBehaviour
{
    public Vector2 direction;
    public float speed = 10.0f;
    public float damage = 10f; // 子弹伤害值

    private static Material darkMaterial;
    private SpriteRenderer spriteRenderer;
    private Material originalMaterial;

    private void OnEnable()
    {
        if (!DarkLevelController.IsDarkLevel) return;
        if (!darkMaterial) darkMaterial = Resources.Load<Material>("Enemies/DarkEnemyBullet");
        if (!darkMaterial || !TryGetComponent(out spriteRenderer)) return;

        // 暗处保持弹芯和红边可见，由相机 Bloom 扩散，不给每颗弹添加灯光。
        originalMaterial = spriteRenderer.sharedMaterial;
        spriteRenderer.sharedMaterial = darkMaterial;
    }

    private void OnDisable()
    {
        if (spriteRenderer) spriteRenderer.sharedMaterial = originalMaterial;
        spriteRenderer = null;
    }

    void Update()
    {
        transform.Translate(direction.normalized * speed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        // 碰撞到玩家时造成伤害
        if (collision.gameObject.CompareTag("Player"))
        {
            Player.player1.TakeDamage(damage, "敌弹");
        }

        // 无论碰撞到什么都销毁子弹
        this.DestroyGameObjGracefully();
    }
}
