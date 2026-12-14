using System.Collections;
using Unity.Cinemachine;                     // 9주차 심화
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering.Universal;       // 9주차 심화 DecalProjector

public class Gun : NetworkBehaviour {
    public enum State { Ready, Empty, Reloading }
    public State state { get; private set; }   // 서버에서만 의미 있는 값

    public Transform fireTransform;
    public ParticleSystem muzzleFlashEffect;
    public ParticleSystem shellEjectEffect;
    public GunData gunData;

    // 9주차 심화 연출 — 전부 각 PC 의 로컬 자원 (NetworkObject 아님)
    public Light muzzleLight;
    [Header("Bullet Hole")]
    public DecalProjector bulletHolePrefab;
    public int bulletHoleCount = 30;
    private DecalProjector[] bulletHoles;
    private int bulletHoleIndex;
    private CinemachineImpulseSource impulseSource;

    private LineRenderer bulletLineRenderer;
    private AudioSource gunAudioPlayer;
    private float fireDistance = 50f;
    private float lastFireTime;

    // 탄약 = 지속 상태 → NetworkVariable (쓰기 : 서버)
    private NetworkVariable<int> netAmmoRemain = new NetworkVariable<int>();
    private NetworkVariable<int> netMagAmmo = new NetworkVariable<int>();
    public int ammoRemain { get => netAmmoRemain.Value; set => netAmmoRemain.Value = value; }
    public int magAmmo { get => netMagAmmo.Value; set => netMagAmmo.Value = value; }

    private void Awake() {
        gunAudioPlayer = GetComponent<AudioSource>();
        bulletLineRenderer = GetComponent<LineRenderer>();
        bulletLineRenderer.positionCount = 2;
        bulletLineRenderer.enabled = false;
        impulseSource = GetComponent<CinemachineImpulseSource>();
        if (muzzleLight == null) muzzleLight = GetComponentInChildren<Light>();   // 9주차 심화 — Inspector 칸이 비었을 때 안전장치

        // 9주차 심화 탄흔 링 버퍼 — 모든 PC 가 자기 화면용으로 만든다
        bulletHoles = new DecalProjector[bulletHoleCount];
        for (int i = 0; i < bulletHoleCount; i++) {
            bulletHoles[i] = Instantiate(bulletHolePrefab);
            bulletHoles[i].gameObject.SetActive(false);
        }
    }

    public override void OnNetworkDespawn() {
        // 플레이어가 나가면 그 사람의 탄흔도 치운다 (링 버퍼는 씬 오브젝트라 자동으로 사라지지 않는다)
        if (bulletHoles == null) return;
        foreach (DecalProjector hole in bulletHoles) if (hole != null) Destroy(hole.gameObject);
    }

    public override void OnNetworkSpawn() {
        if (!IsServer) return;   // 1부 OnEnable 의 초기화 → 서버 전용
        ammoRemain = gunData.startAmmoRemain;
        magAmmo = gunData.magCapacity;
        state = State.Ready;
        lastFireTime = 0;
    }

    private void OnEnable()
    {
        if (!IsSpawned || !IsServer) return;    // 처음 생성될 때(스폰 전)는 건너뜀
        state = magAmmo > 0 ? State.Ready : State.Empty;
    }

    // PlayerShooter(서버)가 호출
    public void Fire() {
        if (!IsServer) return;
        if (state == State.Ready && Time.time >= lastFireTime + gunData.timeBetFire) {
            lastFireTime = Time.time;
            Shot();
        }
    }

    private void Shot() {
        RaycastHit hit;
        Vector3 hitPosition;
        Vector3 hitNormal = Vector3.up;
        bool leaveHole = false;                       // 9주차 심화 : 맞힌 대상이 없는 벽 · 바닥에만 탄흔

        if (Physics.Raycast(fireTransform.position, fireTransform.forward, out hit, fireDistance)) {
            IDamageable target = hit.collider.GetComponent<IDamageable>();
            if (target != null) target.OnDamage(gunData.damage, hit.point, hit.normal);
            else leaveHole = true;
            hitPosition = hit.point;
            hitNormal = hit.normal;
        } else {
            hitPosition = fireTransform.position + fireTransform.forward * fireDistance;
        }

        ShotEffectRpc(hitPosition, hitNormal, leaveHole);   // 연출은 모두에게
        magAmmo--;
        if (magAmmo <= 0) state = State.Empty;
    }

    [Rpc(SendTo.Everyone)]
    private void ShotEffectRpc(Vector3 hitPosition, Vector3 hitNormal, bool leaveHole) {
        if (IsOwner) impulseSource.GenerateImpulse();   // 9주차 심화 반동 — 쏜 사람 카메라만
        if (leaveHole) PlaceBulletHole(hitPosition, hitNormal);   // 9주차 심화 탄흔 — 모든 PC 가 같은 자리에
        StartCoroutine(ShotEffect(hitPosition));
    }

    // 1부 + 9주차 심화 — 각 PC가 자기 화면에서 재생
    private IEnumerator ShotEffect(Vector3 hitPosition) {
        muzzleFlashEffect.Play();
        if (muzzleLight != null) muzzleLight.enabled = true;                              // 9주차 심화
        shellEjectEffect.Play();
        gunAudioPlayer.pitch = Random.Range(0.94f, 1.06f);       // 9주차 심화
        gunAudioPlayer.PlayOneShot(gunData.shotClip);
        bulletLineRenderer.SetPosition(0, fireTransform.position);
        bulletLineRenderer.SetPosition(1, hitPosition);
        bulletLineRenderer.enabled = true;
        yield return new WaitForSeconds(0.03f);
        bulletLineRenderer.enabled = false;
        if (muzzleLight != null) muzzleLight.enabled = false;                             // 9주차 심화
    }

    // 9주차 심화 — 링 버퍼에서 가장 오래된 탄흔부터 재사용
    private void PlaceBulletHole(Vector3 point, Vector3 normal) {
        DecalProjector hole = bulletHoles[bulletHoleIndex];
        bulletHoleIndex = (bulletHoleIndex + 1) % bulletHoleCount;
        hole.transform.SetPositionAndRotation(
            point,
            Quaternion.LookRotation(-normal, Random.insideUnitSphere));
        hole.gameObject.SetActive(true);
    }

    // PlayerShooter(서버)가 호출
    public bool Reload() {
        if (!IsServer) return false;
        if (state == State.Reloading || ammoRemain <= 0 || magAmmo >= gunData.magCapacity) return false;
        StartCoroutine(ReloadRoutine());
        return true;
    }

    private IEnumerator ReloadRoutine() {
        state = State.Reloading;
        ReloadSoundRpc();
        yield return new WaitForSeconds(gunData.reloadTime);

        int ammoToFill = gunData.magCapacity - magAmmo;
        if (ammoRemain < ammoToFill) ammoToFill = ammoRemain;
        magAmmo += ammoToFill;
        ammoRemain -= ammoToFill;
        state = State.Ready;
    }

    [Rpc(SendTo.Everyone)]
    private void ReloadSoundRpc() {
        gunAudioPlayer.PlayOneShot(gunData.reloadClip);
    }
}