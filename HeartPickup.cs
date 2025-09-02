using UnityEngine;

public class HeartPickup : MonoBehaviour
{
    public int healAmount = 1;
    public bool destroyIfFull = true;   // true = ชนแล้วลบทันทีแม้เลือดเต็ม

    private void OnTriggerEnter2D(Collider2D other)
    {
        // หา Health จากวัตถุที่ชน (หรือพาเรนต์)
        var hp = other.GetComponentInParent<Health>();
        if (hp == null) return;

        // ถ้าเลือดเต็มอยู่แล้วและไม่อยากให้ของหาย ให้ return ได้
        if (hp.currentHP >= hp.maxHP && !destroyIfFull) return;

        hp.Heal(healAmount);            // เพิ่มเลือด
        Destroy(gameObject);            // ของหายไป
    }
}
