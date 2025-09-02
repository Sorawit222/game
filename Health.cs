using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("HP")]
    public int maxHP = 4;
    public int currentHP = 4;

    [Header("Options")]
    public bool startFullOnPlay = true;        // เริ่มเกมให้เต็มเสมอ

    [Header("Death Handling")]
    public float deathConfirmDelay = 0.15f;    // หน่วงยืนยันก่อนตายจริง (กันเฟรมชนฮีล)
    public string deathTrigger = "Dead";       // ชื่อ Trigger ใน Animator (เช่น Dead)
    public bool disableControllerOnDeath = true;
    public bool zeroVelocityOnDeath = true;

    Coroutine deathCo;
    bool deathProcessed;

    // cache optional comps
    Animator anim;
    Rigidbody2D rb;

    [Header("Control To Disable (ใส่ PlayerController ตรงนี้)")]
    [SerializeField] Behaviour controllerLike; // ลาก PlayerController มาใส่ (แนะนำ)

    public event Action<int,int> OnHPChanged;
    public event Action OnDied;

    public bool IsDead => deathProcessed;

    void Awake(){
        // เติมเลือดตอนเริ่ม
        currentHP = startFullOnPlay ? maxHP : Mathf.Clamp(currentHP, 0, maxHP);

        anim = GetComponent<Animator>();
        rb   = GetComponent<Rigidbody2D>();

        // ถ้ายังไม่ได้ลากใน Inspector ให้ลองหา PlayerController ให้เอง
        if (!controllerLike)
            controllerLike = GetComponent<PlayerController>() ?? (Behaviour)GetComponentInChildren<PlayerController>(true);

        // กันพลาด: ห้ามชี้ไปที่ Animator เด็ดขาด
        if (controllerLike is Animator) controllerLike = null;

        OnHPChanged?.Invoke(currentHP, maxHP);
        deathProcessed = (currentHP <= 0);
    }

    public void TakeDamage(int amount){
        if (amount <= 0 || deathProcessed) return;

        currentHP = Mathf.Max(0, currentHP - amount);
        OnHPChanged?.Invoke(currentHP, maxHP);

        if (currentHP == 0){
            if (deathCo != null) StopCoroutine(deathCo);
            deathCo = StartCoroutine(CoConfirmDeath());
        }
    }

    public void Heal(int amount){
        if (amount <= 0 || deathProcessed) return;

        int prev = currentHP;
        currentHP = Mathf.Min(maxHP, currentHP + amount);

        if (prev == 0 && currentHP > 0 && deathCo != null){
            StopCoroutine(deathCo);
            deathCo = null;
        }

        OnHPChanged?.Invoke(currentHP, maxHP);
    }

    public void AddMaxHeart(int add, bool healToFull = true){
        if (add <= 0 || deathProcessed) return;

        maxHP += add;
        if (healToFull) currentHP = maxHP;
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);
        OnHPChanged?.Invoke(currentHP, maxHP);
    }

    IEnumerator CoConfirmDeath(){
        yield return new WaitForSecondsRealtime(deathConfirmDelay);
        deathCo = null;
        if (currentHP == 0) Die();
    }

    void Die(){
        if (deathProcessed) return;
        deathProcessed = true;

        // เล่นอนิเมตาย (ถ้ามี Trigger ใช้ Trigger; ถ้าไม่มีก็ CrossFade เข้า state Dead ตรง ๆ)
        if (anim){
            if (!string.IsNullOrEmpty(deathTrigger) && HasParam(anim, deathTrigger, AnimatorControllerParameterType.Trigger))
                anim.SetTrigger(deathTrigger);
            else
                anim.CrossFade("Dead", 0.05f, 0, 0f); // ต้องมี state ชื่อ Dead หรือแก้ชื่อให้ตรง
        }

        // ปิดการควบคุมเฉพาะคอนโทรลเลอร์ ไม่แตะ Animator
        if (disableControllerOnDeath && controllerLike && !(controllerLike is Animator))
            controllerLike.enabled = false;

        if (zeroVelocityOnDeath && rb){
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        OnDied?.Invoke();
    }

    // ------ helpers ------
    static bool HasParam(Animator a, string name, AnimatorControllerParameterType type){
        if (!a || string.IsNullOrEmpty(name)) return false;
        foreach (var p in a.parameters) if (p.type == type && p.name == name) return true;
        return false;
    }

    // เผื่ออยากตั้งจากภายนอกด้วยโค้ด
    public void SetControllerToDisable(Behaviour b){
        if (b is Animator) return; // ไม่รับ Animator
        controllerLike = b;
    }
}
