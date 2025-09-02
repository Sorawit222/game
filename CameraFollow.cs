using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;          // Player
    public float smoothTime = 0.2f;   // ยิ่งมากยิ่งหน่วง (ลื่น)
    public Vector2 offset;            // เลื่อนกล้องจากเป้า

    // ขอบเขตกล้อง (ถ้าไม่อยากจำกัด ปล่อยเป็นค่าใหญ่ ๆ)
    public Vector2 minBounds = new Vector2(-9999, -9999);
    public Vector2 maxBounds = new Vector2( 9999,  9999);

    // โซนที่ผู้เล่นขยับนิด ๆ กล้องยังไม่ขยับ (หน่วยเป็น world units)
    public Vector2 deadZone = new Vector2(0.3f, 0.2f);

    // เงยไปข้างหน้าตามทิศทางการเคลื่อนที่
    public float lookAheadDistance = 1.2f; // 0 = ปิด
    Vector3 _vel;
    float _lastX;

    void LateUpdate()
    {
        if (!target) return;

        // คำนวณทิศทาง X ของเป้า
        float dx = (target.position.x - _lastX);
        float dir = Mathf.Sign(dx);
        _lastX = target.position.x;

        // ตำแหน่งที่อยากให้กล้องไป
        Vector3 desired = new Vector3(
            target.position.x + offset.x + (lookAheadDistance * dir),
            target.position.y + offset.y,
            -10f
        );

        // Dead-zone: ถ้าเป้าอยู่ใกล้ตำแหน่งกล้องมาก ๆ ยังไม่ต้องขยับ
        Vector3 pos = transform.position;
        if (Mathf.Abs(desired.x - pos.x) < deadZone.x) desired.x = pos.x;
        if (Mathf.Abs(desired.y - pos.y) < deadZone.y) desired.y = pos.y;

        // SmoothDamp ทำให้เคลื่อนเนียน
        Vector3 smoothed = Vector3.SmoothDamp(pos, desired, ref _vel, smoothTime);

        // จำกัดขอบเขต
        float clampX = Mathf.Clamp(smoothed.x, minBounds.x, maxBounds.x);
        float clampY = Mathf.Clamp(smoothed.y, minBounds.y, maxBounds.y);
        transform.position = new Vector3(clampX, clampY, desired.z);
    }
}
