using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 씬을 다 읽은 참가자부터 서버가 한 명씩 플레이어를 스폰한다.
public class PlayerSpawner : NetworkBehaviour
{
    public static PlayerSpawner instance { get; private set; }

    public NetworkObject playerPrefab;
    public Transform[] spawnPoints;

    private int spawnCount; // 지금까지 만든 캐릭터 수 (스폰 지점을 차례로 쓰기 위해)

    private void Awake() { instance = this; }

    // 참가자 한 명이 씬 로드를 끝낼 때마다 서버에서 불린다.
    // SessionLobbyUI.StartGame() 이 씬을 넘기기 전에 이 메서드를 알림에 연결해 둔다.
    public static void OnLoadComplete(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
    {
        Debug.Log("LoadComplete : client" + clientId + " / " + sceneName);
        if (!NetworkManager.Singleton.IsServer) return;
        if (instance == null || sceneName != instance.gameObject.scene.name) return;
        instance.SpawnPlayer(clientId);
    }
    
    // 스폰 지점을 차례로 배정해 이 참가자의 캐릭터를 만든다.
    private void SpawnPlayer(ulong clientId)
    {
        if (NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject != null) return; // 이미 있으면 건너뜀
        Transform point = spawnPoints[spawnCount++ % spawnPoints.Length];
        NetworkObject player = Instantiate(playerPrefab, point.position, point.rotation);
        player.SpawnAsPlayerObject(clientId, true);     // 이 참가자를 오너로
    }

}
