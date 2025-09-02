using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    [Header("UI Panel (ปล่อยว่าง = ใช้ gameObject นี้)")]
    public GameObject panelRoot;               // ถ้าสคริปต์ติดบน Panel เดียวกัน จะซ่อนด้วย CanvasGroup

    [Header("Target")]
    public Health target;                      // Health ของ Player (ว่างได้จะหา Tag=Player)
    public Behaviour controlsToDisable;        // ใส่ PlayerController เพื่อตัดการบังคับ (ว่างได้ จะหาอัตโนมัติ)

    [Header("Death Animation (ใช้สำหรับการรอ)")]
    public string deadStateOrTag = "Dead";     // ชื่อ State หรือ Tag ของ state ตาย
    public float waitForEnterMax = 2f;         // เวลารอเข้า Dead สูงสุด
    public float fallbackWait = 1f;            // ถ้าไม่มี Animator ให้หน่วงเท่านี้

    [Header("UI")]
    public Button firstSelectOnShow;           // ปุ่มที่จะโฟกัสเมื่อแผงโชว์ (เช่น ปุ่ม Retry)

    Animator anim;
    Rigidbody2D rb;
    CanvasGroup cg;                            // ใช้ซ่อนถ้า panelRoot == gameObject

    void Start()
    {
        if (!panelRoot) panelRoot = gameObject;

        // ซ่อน Panel แบบไม่ปิดสคริปต์
        if (panelRoot == gameObject)
        {
            cg = GetComponent<CanvasGroup>();
            if (!cg) cg = gameObject.AddComponent<CanvasGroup>();
            HideCanvasGroup();
        }
        else
        {
            panelRoot.SetActive(false);
        }

        if (!target)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) target = p.GetComponent<Health>();
        }

        if (target)
        {
            anim = target.GetComponent<Animator>();
            rb   = target.GetComponent<Rigidbody2D>();

            // หา PlayerController ให้อัตโนมัติถ้าไม่ถูกลากมา
            if (!controlsToDisable)
                controlsToDisable = target.GetComponent<PlayerController>() ??
                                    (Behaviour)target.GetComponentInChildren<PlayerController>(true);

            // กันพลาด ไม่ใช้ Animator เป็น controlsToDisable
            if (controlsToDisable is Animator) controlsToDisable = null;

            target.OnDied += OnPlayerDied;
        }
    }

    void OnDestroy()
    {
        if (target) target.OnDied -= OnPlayerDied;
    }

    void OnPlayerDied()
    {
        // ปิดการบังคับผู้เล่น แต่ "ไม่หยุดเวลา"
        if (controlsToDisable) controlsToDisable.enabled = false;
        if (rb) { rb.velocity = Vector2.zero; rb.angularVelocity = 0f; }

        // โชว์แผง Game Over (โลกยังเดินต่อได้)
        ShowPanel();

        // แค่ "รอ" อนิเมชั่นตาย (Health เป็นคนยิง Trigger ไปแล้ว)
        StartCoroutine(CoWaitDeathThenFocusUI());
    }

    IEnumerator CoWaitDeathThenFocusUI()
    {
        if (anim)
        {
            // รอจนเข้า state/tag Dead (กันหลุดลูปด้วยเวลาสูงสุด)
            float t = 0f;
            while (t < waitForEnterMax)
            {
                var s = anim.GetCurrentAnimatorStateInfo(0);
                if (s.IsName(deadStateOrTag) || s.IsTag(deadStateOrTag)) break;
                t += Time.deltaTime;
                yield return null;
            }

            // รอให้คลิป Dead เล่นจบ (หรือตัดบล็อกนี้ออกถ้าไม่อยากรอจนจบ)
            while (anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 0.99f)
                yield return null;
        }
        else
        {
            // ไม่มี Animator ก็หน่วงสั้น ๆ
            yield return new WaitForSeconds(fallbackWait);
        }

        // โฟกัสปุ่มเริ่มใหม่ เพื่อให้กดคีย์/จอยได้ทันที
        if (firstSelectOnShow)
            EventSystem.current?.SetSelectedGameObject(firstSelectOnShow.gameObject);
    }

    public void Retry()
    {
        // ไม่แตะ timeScale เลยตามที่ต้องการ
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- helpers ----------
    void ShowPanel()
    {
        if (panelRoot == gameObject) ShowCanvasGroup();
        else panelRoot.SetActive(true);
    }

    void HideCanvasGroup()
    {
        cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
    }
    void ShowCanvasGroup()
    {
        cg.alpha = 1f; cg.blocksRaycasts = true; cg.interactable = true;
    }
}
