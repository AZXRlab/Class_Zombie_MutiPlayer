using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerShooter : NetworkBehaviour {
    public Gun gun;
    public Transform gunPivot;
    public Transform leftHandMount;
    public Transform rightHandMount;

    private PlayerInput playerInput;
    private Animator playerAnimator;
    private NetworkAnimator networkAnimator;

    private void Start() {
        playerInput = GetComponent<PlayerInput>();
        playerAnimator = GetComponent<Animator>();
        networkAnimator = GetComponent<NetworkAnimator>();
    }

    private void OnEnable() { gun.gameObject.SetActive(true); }
    private void OnDisable() { gun.gameObject.SetActive(false); }

    private void Update() {
        // 판정은 서버
        if (IsServer) {
            if (playerInput.fire) {
                gun.Fire();
            } else if (playerInput.reload) {
                if (gun.Reload()) networkAnimator.SetTrigger("Reload");
            }
        }
        // 내 탄약 UI 는 내 화면에만
        if (IsOwner) UpdateUI();
    }

    private void UpdateUI() {
        if (gun != null && UIManager.instance != null) {
            UIManager.instance.UpdateAmmoText(gun.magAmmo, gun.ammoRemain);
        }
    }

    // OnAnimatorIK( ) 는 1부 코드 그대로 — 모든 PC가 자기 화면의 손 위치를 각자 계산한다
    private void OnAnimatorIK(int layerIndex) 
    {
        gunPivot.position = playerAnimator.GetIKHintPosition(AvatarIKHint.RightElbow);

        playerAnimator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1.0f);
        playerAnimator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 1.0f);
        playerAnimator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandMount.position);
        playerAnimator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandMount.rotation);

        playerAnimator.SetIKPositionWeight(AvatarIKGoal.RightHand, 1.0f);
        playerAnimator.SetIKRotationWeight(AvatarIKGoal.RightHand, 1.0f);
        playerAnimator.SetIKPosition(AvatarIKGoal.RightHand, rightHandMount.position);
        playerAnimator.SetIKRotation(AvatarIKGoal.RightHand, rightHandMount.rotation);
    }
}