using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public class ZombieSpawner : NetworkBehaviour {
    public Zombie zombiePrefab;
    public ZombieData[] zombieDatas;
    public Transform[] spawnPoints;

    [Header("Mood")]
    public Volume nightVolume;
    public int fullNightWave = 8;
    public float moodBlendSpeed = 0.5f;

    private List<Zombie> zombies = new List<Zombie>();

    private NetworkVariable<int> netWave = new NetworkVariable<int>();
    private NetworkVariable<int> netZombieCount = new NetworkVariable<int>();

    private void Update() {
        if (!IsSpawned) return;

        if (IsServer) {
            bool gameover = GameManager.instance != null && GameManager.instance.isGameover;
            if (!gameover && zombies.Count <= 0) SpawnWave();
            netZombieCount.Value = zombies.Count;
        }
        UIManager.instance.UpdateWaveText(netWave.Value, netZombieCount.Value);

        float targetWeight = Mathf.Clamp01((float)netWave.Value / fullNightWave);
        if (nightVolume != null) nightVolume.weight = Mathf.MoveTowards(nightVolume.weight, targetWeight, moodBlendSpeed * Time.deltaTime);
    }

    private void SpawnWave() {
        GameManager.instance.ReviveAll();     // 웨이브 시작 시 부활
        netWave.Value++;
        int spawnCount = Mathf.RoundToInt(netWave.Value * 1.5f);
        for (int i = 0; i < spawnCount; i++) CreateZombie();
    }

    private void CreateZombie() {
        ZombieData zombieData = zombieDatas[Random.Range(0, zombieDatas.Length)];
        Vector3 spawnPos = Vector3.zero;
        bool found = false;
        for (int i = 0; i < spawnPoints.Length; i++) {
            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            if (NavMesh.SamplePosition(spawnPoint.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) {
                spawnPos = hit.position;
                found = true;
                break;
            }
            Debug.LogWarning($"{spawnPoint.name} 근처 2m 안에 NavMesh 가 없다", spawnPoint);
        }
        if (!found) return;

        Zombie zombie = Instantiate(zombiePrefab, spawnPos, Quaternion.identity);
        zombie.Setup(zombieData);
        zombie.NetworkObject.Spawn(true);
        zombies.Add(zombie);

        zombie.onDeath += () => zombies.Remove(zombie);
        zombie.onDeath += () => StartCoroutine(DespawnAfter(zombie, 10f));
        zombie.onDeath += () => GameManager.instance.AddScore(100);
    }

    private IEnumerator DespawnAfter(Zombie zombie, float delay) {
        yield return new WaitForSeconds(delay);
        if (zombie != null && zombie.IsSpawned) zombie.NetworkObject.Despawn(true);
    }

    // 재시작 시 남은 좀비 제거 + 웨이브 0
    public void ResetWaves() {
        if (!IsServer) return;
        foreach (Zombie zombie in zombies) {
            if (zombie != null && zombie.IsSpawned) zombie.NetworkObject.Despawn(true);
        }
        zombies.Clear();
        netWave.Value = 0;
    }
}