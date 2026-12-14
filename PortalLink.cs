using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PortalLink : MonoBehaviour
{
    [Header("資料庫引用")]
    public PortalData registry;

    [Header("門的設定")]
    public string myPortalID;       // 本門的 ID
    public string targetPortalID;   // 對接目標門的 ID

    [Header("傳送出現點（子物件）")]
    public Transform spawnPoint;    // 主角從別處傳送過來時出現的位置

    // 目前場景中已載入的門（用來讓 SceneLoader 查詢出生點）
    private static readonly System.Collections.Generic.Dictionary<string, PortalLink> loaded = new();

    public static bool TryGet(string id, out PortalLink portal) => loaded.TryGetValue(id, out portal);

    private void Awake()
    {
        if (spawnPoint == null)
        {
            Transform child = transform.Find("SpawnPoint");
            spawnPoint = child != null ? child : transform;
        }
    }

    private void OnEnable() { if (!string.IsNullOrEmpty(myPortalID)) loaded[myPortalID] = this; }
    private void OnDisable() { if (loaded.TryGetValue(myPortalID, out var p) && p == this) loaded.Remove(myPortalID); }

    private void Reset() => GetComponent<Collider2D>().isTrigger = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (SceneLoader.Instance == null || !SceneLoader.Instance.CanTransition) return;

        PortalInfo targetInfo = registry.GetPortal(targetPortalID);
        if (targetInfo == null)
        {
            Debug.LogError($"[Portal] 找不到目標門的資料：{targetPortalID}");
            return;
        }

        SceneLoader.Instance.GoToPortal(targetInfo.sceneName, targetPortalID);
    }
}