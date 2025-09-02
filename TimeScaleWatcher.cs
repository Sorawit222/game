using UnityEngine;

public class TimeScaleWatcher : MonoBehaviour
{
    float last = -1f;
    void Update()
    {
        if (!Mathf.Approximately(Time.timeScale, last))
        {
            Debug.Log($"[Watcher] Time.timeScale => {Time.timeScale}");
            last = Time.timeScale;
        }
    }
}
