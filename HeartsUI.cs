using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HeartsUI : MonoBehaviour
{
    public Health target;              // ลาก Health ของ Player ใส่ช่องนี้ (หรือปล่อยว่างให้ค้นหา Tag=Player)
    public RectTransform container;    // ถ้าไม่ใส่ จะใช้ของตัวเอง
    public Image heartPrefab;          // Prefab ของหัวใจ 1 ดวง (Image)
    public Color fullColor  = new Color(0.94f, 0.26f, 0.26f); // แดง
    public Color emptyColor = new Color(0.16f, 0.19f, 0.28f); // เทาเข้ม

    readonly List<Image> hearts = new();

    void Awake(){
        if (!container) container = GetComponent<RectTransform>();
    }

    void Start(){
        // auto-find ถ้าไม่ตั้ง target มา
        if (!target){
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) target = p.GetComponent<Health>();
        }

        if (target){
            target.OnHPChanged += Refresh;
            Build(target.maxHP);
            Refresh(target.currentHP, target.maxHP);
        }
    }

    void OnDestroy(){
        if (target) target.OnHPChanged -= Refresh;
    }

    // เผื่ออนาคตอยากเปลี่ยนเป้าหมายด้วยโค้ด (ไม่เกี่ยวกับระบบคลาส)
    public void SetTarget(Health h){
        if (target) target.OnHPChanged -= Refresh;
        target = h;
        if (target){
            target.OnHPChanged += Refresh;
            Build(target.maxHP);
            Refresh(target.currentHP, target.maxHP);
        } else {
            Build(0);
        }
    }

    void Build(int max){
        foreach (Transform c in container) Destroy(c.gameObject);
        hearts.Clear();
        for (int i = 0; i < max; i++){
            var img = Instantiate(heartPrefab, container);
            img.gameObject.SetActive(true);
            hearts.Add(img);
        }
    }

    void Refresh(int cur, int max){
        if (max != hearts.Count) Build(max);
        for (int i = 0; i < hearts.Count; i++){
            hearts[i].color = (i < cur) ? fullColor : emptyColor;
        }
    }
}
