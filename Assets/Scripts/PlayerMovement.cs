using Unity.Netcode;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour 
{   // MonoBehaviour → NetworkBehaviour
    public float moveSpeed = 5f;
    public float rotateSpeed = 180f;

    private PlayerInput playerInput;
    private Rigidbody playerRigidbody;
    private Animator playerAnimator;

    private void Start() {
        playerInput = GetComponent<PlayerInput>();
        playerRigidbody = GetComponent<Rigidbody>();
        playerAnimator = GetComponent<Animator>();
    }

    private void FixedUpdate() {
        if (!IsServer) return;   // ★ 서버만 이동을 계산한다

        Rotate();
        Move();
        playerAnimator.SetFloat("Move", playerInput.move);   // NetworkAnimator 가 모두에게 전달
    }

    private void Move() {
        Vector3 moveDistance = playerInput.move * transform.forward * moveSpeed * Time.deltaTime;
        playerRigidbody.MovePosition(playerRigidbody.position + moveDistance);
    }

    private void Rotate() {
        float turn = playerInput.rotate * rotateSpeed * Time.deltaTime;
        playerRigidbody.rotation = playerRigidbody.rotation * Quaternion.Euler(0, turn, 0f);
    }
}