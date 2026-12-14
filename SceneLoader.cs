using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }
    public bool CanTransition { get; private set; } = true;

    [SerializeField] string firstRoom = "Entry";
    [SerializeField] Transform player;

    string currentRoom;
    bool isLoading;

    void Awake() => Instance = this;

    IEnumerator Start()
    {
        yield return LoadRoom(firstRoom, "Default");
    }

    public void GoTo(string roomName, string spawnId)
    {
        if (!isLoading) StartCoroutine(LoadRoom(roomName, spawnId));
    }

    IEnumerator LoadRoom(string roomName, string spawnId)
    {
        isLoading = true;

        // 卸載舊房間
        if (!string.IsNullOrEmpty(currentRoom))
            yield return SceneManager.UnloadSceneAsync(currentRoom);

        // 加疊載入新房間
        yield return SceneManager.LoadSceneAsync(roomName, LoadSceneMode.Additive);
        currentRoom = roomName;

        // 設為 Active Scene（光照、新生成物件會歸到這個 scene）
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(roomName));

        // 把主角移到出生點
        foreach (var sp in FindObjectsByType<SpawnPoint>())
        {
            if (sp.id == spawnId)
            {
                player.position = sp.transform.position;
                break;
            }
        }

        isLoading = false;
    }

    public void GoToPortal(string roomName, string portalId)
    {
        if (!isLoading) StartCoroutine(LoadRoomByPortal(roomName, portalId));
    }

    IEnumerator LoadRoomByPortal(string roomName, string portalId)
    {
        isLoading = true;
        CanTransition = false;

        if (!string.IsNullOrEmpty(currentRoom))
            yield return SceneManager.UnloadSceneAsync(currentRoom);

        yield return SceneManager.LoadSceneAsync(roomName, LoadSceneMode.Additive);
        currentRoom = roomName;
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(roomName));

        yield return null;   // 等一幀，讓新房間的 OnEnable 把門登記完

        var oldPos = player.position;
        if (PortalLink.TryGet(portalId, out var portal))
        {
            player.position = portal.spawnPoint.position;
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;   // 舊版 Unity 用 velocity
        }
        else
        {
            Debug.LogWarning($"[SceneLoader] 找不到門 {portalId}，主角留在原位");
        }

        yield return new WaitForSeconds(0.3f);   // 冷卻，避免出現點又觸發別的門
        isLoading = false;
        CanTransition = true;
    }
}