using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

public class TimeScaleInvestigator : MonoBehaviour
{
    [Header("Hook to your player Health (optional)")]
    public Health target;                 // ถ้าเว้นว่าง จะหา Tag=Player ให้เอง

    [Header("Behaviour")]
    public bool scanCallsOnStart = true;    // สแกน callsite ตั้งแต่เริ่ม
    public bool watchOnlyAfterDeath = true; // เฝ้าค่าเฉพาะหลัง HP=0
    public bool forceBackToOne = false;     // ถ้าโดนเปลี่ยน จะดันกลับเป็น 1 แล้วเตือน

    [Header("Logs")]
    public bool verbose = true;
    public float logCooldown = 0.25f;       // กัน log ถี่เกิน (วินาทีจริง)

    float lastLoggedRealtime;
    float lastScale = -1f;
    bool watching;

    void Start()
    {
        if (!target)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) target = p.GetComponent<Health>();
        }
        if (target) target.OnDied += OnPlayerDied;

        if (scanCallsOnStart)
            ScanTimeScaleCallsites();

        if (!watchOnlyAfterDeath)
            BeginWatch();
    }

    void OnDestroy()
    {
        if (target) target.OnDied -= OnPlayerDied;
    }

    void OnPlayerDied()
    {
        if (verbose) Debug.Log("[TSI] Health died → begin watching timeScale changes.");
        BeginWatch();
    }

    void BeginWatch()
    {
        if (watching) return;
        watching = true;
        lastScale = Time.timeScale;
        StartCoroutine(CoWatch());
    }

    IEnumerator CoWatch()
    {
        while (watching)
        {
            if (!Mathf.Approximately(Time.timeScale, lastScale))
            {
                float now = Time.realtimeSinceStartup;
                if (now - lastLoggedRealtime >= logCooldown)
                {
                    Debug.LogWarning($"[TSI] Time.timeScale changed {lastScale} → {Time.timeScale} at frame {Time.frameCount} (scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name})");
                    lastLoggedRealtime = now;
                }

                if (forceBackToOne && !Mathf.Approximately(Time.timeScale, 1f))
                {
                    Debug.LogWarning($"[TSI] Forcing Time.timeScale back to 1 (someone changed it).");
                    Time.timeScale = 1f;
                }

                lastScale = Time.timeScale;
            }
            yield return null;
        }
    }

    // ===== static analysis: find callsites to Time.set_timeScale(float) =====
    [ContextMenu("Scan Time.timeScale callsites")]
    public void ScanTimeScaleCallsites()
    {
        try
        {
            var setter = typeof(Time).GetProperty("timeScale")?.GetSetMethod();
            if (setter == null)
            {
                Debug.LogWarning("[TSI] Cannot resolve Time.timeScale setter.");
                return;
            }

            // เลือกเฉพาะ Assembly เกม (ตระกูล Assembly-CSharp)
            var results = new List<string>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var n = asm.GetName().Name;
                if (!n.StartsWith("Assembly-CSharp", StringComparison.Ordinal)) continue;

                foreach (var type in SafeGetTypes(asm))
                {
                    if (type == null) continue;
                    foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    {
                        var body = m.GetMethodBody();
                        if (body == null) continue;

                        var il = body.GetILAsByteArray();
                        if (il == null || il.Length == 0) continue;

                        if (CallsMethod(il, m.Module, setter))
                            results.Add($"{type.FullName}.{m.Name}()");
                    }
                }
            }

            if (results.Count == 0)
                Debug.Log("[TSI] No direct calls to Time.timeScale found in Assembly-CSharp.*");
            else
            {
                Debug.Log($"[TSI] --- Calls to Time.timeScale ({results.Count}) ---");
                foreach (var s in results) Debug.Log("[TSI] " + s);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[TSI] Scan failed: " + e);
        }
    }

    static IEnumerable<Type> SafeGetTypes(Assembly asm)
    {
        try { return asm.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types ?? Array.Empty<Type>(); }
    }

    // ตรวจว่า method นี้มี opcode call/callvirt เรียก setter หรือไม่
    static bool CallsMethod(byte[] il, Module module, MethodInfo targetSetter)
    {
        var opcodeMap = BuildOpcodeMap();

        int i = 0;
        while (i < il.Length)
        {
            short code = il[i++];
            if (code == 0xFE) code = (short)((code << 8) | il[i++]); // multi-byte

            if (!opcodeMap.TryGetValue(code, out var op)) continue;

            if (op == OpCodes.Call || op == OpCodes.Callvirt)
            {
                int token = il[i] | (il[i + 1] << 8) | (il[i + 2] << 16) | (il[i + 3] << 24);
                i += 4;
                MethodBase called;
                try { called = module.ResolveMethod(token); }
                catch { continue; }

                if (called is MethodInfo mi && mi == targetSetter)
                    return true;
            }
            else
            {
                // เดิน index ให้ถูกกับขนาดออเปอแรนด์
                int adv = OperandAdvance(op, il, i);
                i += adv;
            }
        }
        return false;
    }

    // คำนวณจำนวน byte ที่ต้องขยับ index ต่อจากตำแหน่งออเปอแรนด์ (รองรับ InlineSwitch)
    static int OperandAdvance(OpCode op, byte[] il, int idx)
    {
        switch (op.OperandType)
        {
            case OperandType.InlineNone:                return 0;

            case OperandType.ShortInlineI:
            case OperandType.ShortInlineVar:
            case OperandType.ShortInlineBrTarget:
            case OperandType.ShortInlineR:              return 1;

            case OperandType.InlineVar:                 return 2;

            case OperandType.InlineI:
            case OperandType.InlineBrTarget:
            case OperandType.InlineR:
            case OperandType.InlineField:
            case OperandType.InlineMethod:
            case OperandType.InlineSig:
            case OperandType.InlineString:
            case OperandType.InlineTok:
            case OperandType.InlineType:                return 4;

            case OperandType.InlineI8:                  return 8;

            case OperandType.InlineSwitch:
                // 4 bytes = จำนวน target แล้วบวก (จำนวน * 4) สำหรับแต่ละ target
                int count = il[idx] | (il[idx + 1] << 8) | (il[idx + 2] << 16) | (il[idx + 3] << 24);
                return 4 + (count * 4);

            default:                                    return 0;
        }
    }

    static Dictionary<short, OpCode> BuildOpcodeMap()
    {
        var map = new Dictionary<short, OpCode>(256);
        foreach (var fi in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (fi.GetValue(null) is OpCode oc) map[oc.Value] = oc;
        }
        return map;
    }
}
