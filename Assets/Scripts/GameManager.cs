using Unity.Netcode;
using UnityEngine;

public class GameManager : NetworkBehaviour {
    public static GameManager instance {
        get {
            if (m_instance == null) m_instance = FindAnyObjectByType<GameManager>();
            return m_instance;
        }
    }
    private static GameManager m_instance;

    private NetworkVariable<int> netScore = new NetworkVariable<int>();
    private NetworkVariable<bool> netGameover = new NetworkVariable<bool>();

    public bool isGameover => netGameover.Value;

    private void Awake() {
        if (instance != this) Destroy(gameObject);
    }

    public override void OnNetworkSpawn() {
        netScore.OnValueChanged += OnScoreChanged;
        netGameover.OnValueChanged += OnGameoverChanged;
        UIManager.instance.UpdateScoreText(netScore.Value);
        UIManager.instance.SetActiveGameoverUI(netGameover.Value);
    }

    public override void OnNetworkDespawn() {
        netScore.OnValueChanged -= OnScoreChanged;
        netGameover.OnValueChanged -= OnGameoverChanged;
    }

    public void AddScore(int newScore) {
        if (!IsServer || isGameover) return;
        netScore.Value += newScore;
    }

    public void EndGame() {
        if (!IsServer) return;
        netGameover.Value = true;
    }

    // 서버 : 플레이어가 죽을 때마다 호출
    public void CheckAllPlayersDead() {
        if (!IsServer) return;
        foreach (NetworkClient client in NetworkManager.ConnectedClientsList) {
            if (client.PlayerObject == null) continue;
            PlayerHealth playerHealth = client.PlayerObject.GetComponent<PlayerHealth>();
            if (playerHealth != null && !playerHealth.dead) return;
        }
        EndGame();
    }

    // 누구나 재시작 버튼을 누르면 서버에서 실행
    [Rpc(SendTo.Server)]
    public void RequestRestartRpc() {
        if (!isGameover) return;
        netScore.Value = 0;
        FindAnyObjectByType<ZombieSpawner>().ResetWaves();
        ReviveAll();
        netGameover.Value = false;
    }

    // 서버 : 죽은 플레이어를 스폰 지점에서 부활
    public void ReviveAll() {
        if (!IsServer) return;
        Transform[] points = PlayerSpawner.instance.spawnPoints;
        int i = 0;
        foreach (NetworkClient client in NetworkManager.ConnectedClientsList) {
            if (client.PlayerObject == null) continue;
            Transform point = points[i++ % points.Length];
            client.PlayerObject.GetComponent<PlayerHealth>().Revive(point.position, point.rotation);
        }
    }

    private void OnScoreChanged(int previous, int current) => UIManager.instance.UpdateScoreText(current);
    private void OnGameoverChanged(bool previous, bool current) => UIManager.instance.SetActiveGameoverUI(current);
}