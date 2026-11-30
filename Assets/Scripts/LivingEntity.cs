using System;
using Unity.Netcode;
using UnityEngine;

// 생명체 공통 부모 — 체력·사망은 서버가 쓰고 모두가 읽는다
public class LivingEntity : NetworkBehaviour, IDamageable 
{
    public float startingHealth = 100f;

    // 지속 상태 → NetworkVariable (기본 권한 : 읽기 모두 / 쓰기 서버)
    private NetworkVariable<float> netHealth = new NetworkVariable<float>();
    private NetworkVariable<bool> netDead = new NetworkVariable<bool>();

    // 1부와 같은 이름 → 자식 클래스 코드는 그대로 동작
    public float health { get => netHealth.Value; protected set => netHealth.Value = value; }
    public bool dead { get => netDead.Value; protected set => netDead.Value = value; }

    // 서버에서만 발생하는 사망 이벤트 (스포너 · GameManager 가 구독)
    public event Action onDeath;

    public override void OnNetworkSpawn() 
    {
        if (IsServer) {   // 1부 OnEnable 의 초기화를 서버 전용으로 옮김
            dead = false;
            health = startingHealth;
        }
        netHealth.OnValueChanged += HandleHealthChanged;
        netDead.OnValueChanged += HandleDeadChanged;

        // 늦게 들어온 참가자도 현재 값으로 화면을 맞춘다
        OnHealthChanged(health);
        if (dead) OnDeadChanged(true);
    }

    public override void OnNetworkDespawn() 
    {
        netHealth.OnValueChanged -= HandleHealthChanged;
        netDead.OnValueChanged -= HandleDeadChanged;
    }

    private void HandleHealthChanged(float previous, float current) => OnHealthChanged(current);
    private void HandleDeadChanged(bool previous, bool current) => OnDeadChanged(current);

    // 자식이 덮어쓰는 "모든 PC에서 실행되는" 연출 지점
    protected virtual void OnHealthChanged(float current) { }
    protected virtual void OnDeadChanged(bool isDead) { }

    // 이하 판정 — 서버에서만 효력
    public virtual void OnDamage(float damage, Vector3 hitPoint, Vector3 hitNormal) 
    {
        if (!IsServer) return;
        health -= damage;
        if (health <= 0 && !dead) Die();
    }

    public virtual void RestoreHealth(float newHealth) 
    {
        if (!IsServer || dead) return;
        health += newHealth;
    }

    public virtual void Die() 
    {
        if (!IsServer) return;
        dead = true;          // ★ 1부와 순서를 바꿈 : 구독자가 "이미 죽은 상태"를 보게 함 (14주차 전원 사망 검사에 필요)
        onDeath?.Invoke();
    }
}