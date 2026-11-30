using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : LivingEntity {
    public Slider healthSlider;
    public AudioClip deathClip;
    public AudioClip hitClip;
    public AudioClip itemPickupClip;

    [Header("Damage Vignette")]                  // 9주차 심화
    public Material damageVignette;              // M_DamageVignette
    public float vignettePeak = 0.8f;
    public float vignetteDecay = 3f;
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private float vignetteValue;

    private AudioSource playerAudioPlayer;
    private NetworkAnimator networkAnimator;
    private PlayerMovement playerMovement;
    private PlayerShooter playerShooter;

    private void Awake() {
        playerAudioPlayer = GetComponent<AudioSource>();
        networkAnimator = GetComponent<NetworkAnimator>();
        playerMovement = GetComponent<PlayerMovement>();
        playerShooter = GetComponent<PlayerShooter>();
    }

    public override void OnNetworkSpawn() {
        base.OnNetworkSpawn();   // 서버 초기화 + 값 변경 구독
        healthSlider.gameObject.SetActive(true);
        healthSlider.maxValue = startingHealth;
        healthSlider.value = health;
    }

    // ── 연출 : 모든 PC ──
    protected override void OnHealthChanged(float current) {
        healthSlider.value = current;
    }

    protected override void OnDeadChanged(bool isDead) {
        if (!isDead) return;
        healthSlider.gameObject.SetActive(false);
        playerAudioPlayer.PlayOneShot(deathClip);
        playerMovement.enabled = false;
        playerShooter.enabled = false;
    }

    // ── 판정 : 서버 ──
    public override void OnDamage(float damage, Vector3 hitPoint, Vector3 hitNormal) {
        if (!IsServer) return;
        if (!dead) HitEffectRpc();
        base.OnDamage(damage, hitPoint, hitNormal);
    }

    public override void Die() {
        if (!IsServer) return;
        base.Die();
        networkAnimator.SetTrigger("Die");   // Trigger 는 NetworkAnimator 로
    }

    private void OnTriggerEnter(Collider other) {
        if (!IsServer || dead) return;       // 아이템 획득 판정도 서버
        IItem item = other.GetComponent<IItem>();
        if (item != null) {
            item.Use(gameObject);
            PlayPickupSoundRpc();
        }
    }

    // ── 순간 연출 : 서버 → 모두 ──
    [Rpc(SendTo.Everyone)]
    private void HitEffectRpc() {
        playerAudioPlayer.PlayOneShot(hitClip);
        if (IsOwner) vignetteValue = vignettePeak;   // 9주차 심화 피격 비네트 — 맞은 사람 화면에만
    }

    // 9주차 심화 : 비네트 감쇠 (각 PC 로컬. 값이 0 이면 바로 나간다)
    private void Update() {
        if (vignetteValue <= 0f || damageVignette == null) return;
        vignetteValue = Mathf.Max(0f, vignetteValue - vignetteDecay * Time.deltaTime);
        damageVignette.SetFloat(IntensityId, vignetteValue);
    }

    private void OnDisable() {
        if (damageVignette != null) damageVignette.SetFloat(IntensityId, 0f);
    }

    [Rpc(SendTo.Everyone)]
    private void PlayPickupSoundRpc() {
        playerAudioPlayer.PlayOneShot(itemPickupClip);
    }
}