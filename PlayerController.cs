using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Move")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float jumpForce = 10f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundRadius = 0.18f;
    public LayerMask groundMask;

    [Header("Attack Settings")]
    public float clickThreshold = 0.30f;   // เวลาสูงสุดที่นับเป็น double-click (เมาส์ซ้าย)

    [Header("Lock While Attacking")]
    public bool lockMoveWhileAttacking = true;

    Rigidbody2D rb;
    Animator anim;
    Health hp;               // ★ เพิ่ม: อ้างอิง Health
    bool grounded;
    float moveInput;

    // สำหรับจับ single/double click (เมาส์ซ้าย)
    float firstClickTime;
    bool waitingSecondClick;

    // สถานะตาย
    bool isDead = false;     // ★ เพิ่ม: บล็อกอินพุตเมื่อเสียชีวิต

    // Animator hashes
    readonly int hSpeed    = Animator.StringToHash("speed");
    readonly int hGrounded = Animator.StringToHash("grounded");
    readonly int hAttack1  = Animator.StringToHash("attack1");  // single LMB
    readonly int hAttack2  = Animator.StringToHash("attack2");  // ปุ่ม F
    readonly int hAttack3  = Animator.StringToHash("attack3");  // double LMB
    readonly int hDie      = Animator.StringToHash("Dead");      // ★ เพิ่ม: trigger ตาย

    void Awake(){
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        hp = GetComponent<Health>();                 // ★ เพิ่ม
        rb.freezeRotation = true;
    }

    void OnEnable(){
        if (hp != null) hp.OnDied += HandleDied;    // ★ สมัครฟังเหตุการณ์ตาย
    }

    void OnDisable(){
        if (hp != null) hp.OnDied -= HandleDied;    // ★ ยกเลิกสมัคร
    }

    void HandleDied(){                               // ★ ถูกเรียกเมื่อ HP = 0 (ยืนยันตาย)
        isDead = true;

        // หยุดการรอ double-click และอินพุตอื่น ๆ
        waitingSecondClick = false;
        CancelInvoke(nameof(FireAttack1IfNoSecond));

        // หยุดการเคลื่อนที่ทันที
        if (rb){
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        // เล่นอนิเมชันตาย (ให้เล่นต่อได้แม้เกมหยุดเวลา)
        if (anim){
            anim.updateMode = AnimatorUpdateMode.UnscaledTime; // เล่นด้วยเวลาที่ไม่โดน timeScale
            anim.SetFloat(hSpeed, 0f);
            anim.SetBool(hGrounded, grounded);
            anim.ResetTrigger(hAttack1);
            anim.ResetTrigger(hAttack2);
            anim.ResetTrigger(hAttack3);
            anim.SetTrigger(hDie);
        }

        // (ถ้าต้องการให้หยุดฟิสิกส์เลย ให้ปลดคอมเมนต์)
        // if (rb) rb.simulated = false;

        // แนะนำ: ใส่ Animation Event ที่ท้ายคลิปตายเพื่อเรียก GameOverUI.Show() หรือค่อยป๊อป Game Over
    }

    void Update(){
        // ถ้าตายแล้ว ไม่รับอินพุตใด ๆ
        if (isDead) return;

        // รับแกนซ้าย/ขวา
        moveInput = Input.GetAxisRaw("Horizontal");

        // ล็อกการเดินระหว่างโจมตี (ถ้าเลือก)
        if (lockMoveWhileAttacking && IsInAttack()) moveInput = 0f;

        // กระโดด
        if (Input.GetKeyDown(KeyCode.Space) && grounded && !(lockMoveWhileAttacking && IsInAttack())){
            rb.velocity = new Vector2(rb.velocity.x, 0f);
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
        }

        // =========================
        // โจมตี: เมาส์ซ้าย (single/double)
        // =========================
        if (Input.GetMouseButtonDown(0)){
            if (waitingSecondClick && (Time.time - firstClickTime) <= clickThreshold){
                FireAttack3();                         // double click
                waitingSecondClick = false;
                CancelInvoke(nameof(FireAttack1IfNoSecond));
            } else {
                waitingSecondClick = true;             // เริ่มรอคลิกที่สอง
                firstClickTime = Time.time;
                Invoke(nameof(FireAttack1IfNoSecond), clickThreshold);
            }
        }

        // =========================
        // โจมตี: ปุ่ม F = attack2
        // =========================
        if (Input.GetKeyDown(KeyCode.F)){
            waitingSecondClick = false;
            CancelInvoke(nameof(FireAttack1IfNoSecond));
            FireAttack2();
        }

        // =========================
        // ทดสอบลดเลือด: ปุ่ม X
        // =========================
        if (Input.GetKeyDown(KeyCode.X)){
            hp?.TakeDamage(1);
        }
        // (ถ้าต้องการปุ่มฟื้น)
        // if (Input.GetKeyDown(KeyCode.Z)){
        //     hp?.Heal(1);
        // }
    }

    // ยิง single ถ้าไม่เกิด double ภายในเวลา clickThreshold
    void FireAttack1IfNoSecond(){
        if (waitingSecondClick){
            FireAttack1();
        }
        waitingSecondClick = false;
    }

    void FireAttack1(){ anim.SetTrigger(hAttack1); }
    void FireAttack2(){ anim.SetTrigger(hAttack2); }
    void FireAttack3(){ anim.SetTrigger(hAttack3); }

    void FixedUpdate(){
        // อัปเดตสถานะพื้นเสมอ (แม้ตายแล้ว)
        grounded = Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundMask);

        if (isDead){
            // ขณะตาย: ไม่ขยับเอง แต่ยังให้แรงโน้มถ่วงทำงานได้ (ถ้าต้องการ)
            // ล็อกความเร็วแกน X ไว้กับที่
            rb.velocity = new Vector2(0f, rb.velocity.y);

            // ส่งค่า Animator ให้เป็นศูนย์
            anim.SetFloat(hSpeed, 0f);
            anim.SetBool(hGrounded, grounded);
            return;
        }

        // เคลื่อนที่ เดิน/วิ่ง
        bool runHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float targetSpeed = (runHeld ? runSpeed : walkSpeed) * moveInput;

        if (lockMoveWhileAttacking && IsInAttack()) targetSpeed = 0f;

        rb.velocity = new Vector2(targetSpeed, rb.velocity.y);

        // หันหน้า
        if (moveInput != 0) transform.localScale = new Vector3(Mathf.Sign(moveInput), 1, 1);

        // ส่งค่าเข้า Animator
        float speed01 = Mathf.Clamp01(Mathf.Abs(rb.velocity.x) / runSpeed);
        anim.SetFloat(hSpeed, speed01);
        anim.SetBool(hGrounded, grounded);
    }

    bool IsInAttack(){
        var st = anim.GetCurrentAnimatorStateInfo(0);
        // แนะนำให้ใส่ Tag "Attack" ให้ state โจมตีทั้งหมดใน Animator
        return st.IsTag("Attack") || st.IsName("Attack1") || st.IsName("Attack2") || st.IsName("Attack3");
    }

    void OnDrawGizmosSelected(){
        if (groundCheck){
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
        }
        // ❗ เอา logic อินพุตออกจากตรงนี้แล้ว (Gizmos ห้ามมีอินพุต)
    }
}
