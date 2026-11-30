using Unity.Netcode;
using UnityEngine;

// 오너가 키보드를 읽어 서버로 보내고, 서버는 검증한 값을 프로퍼티에 담는다
// 프로퍼티 이름(move, rotate, fire, reload)은 1부와 같다 → PlayerMovement · PlayerShooter 는 그대로 읽는다
public class PlayerInput : NetworkBehaviour 
{
    public string moveAxisName = "Vertical";
    public string rotateAxisName = "Horizontal";
    public string fireButtonName = "Fire1";
    public string reloadButtonName = "Reload";

    // 서버가 읽는 값
    public float move { get; private set; }
    public float rotate { get; private set; }
    public bool fire { get; private set; }
    public bool reload { get; private set; }

    // 연속 입력 = 상태 → 오너가 쓰는 NetworkVariable
    private NetworkVariable<float> netMove = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private NetworkVariable<float> netRotate = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private NetworkVariable<bool> netFire = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private void Update() {
        if (!IsSpawned) return;

        // ① 오너 : 키보드를 읽어 네트워크 변수에 쓴다
        if (IsOwner) {
            bool gameover = GameManager.instance != null && GameManager.instance.isGameover;
            netMove.Value = gameover ? 0f : Input.GetAxis(moveAxisName);
            netRotate.Value = gameover ? 0f : Input.GetAxis(rotateAxisName);
            netFire.Value = !gameover && Input.GetButton(fireButtonName);

            if (!gameover && Input.GetButtonDown(reloadButtonName)) {
                ReloadRpc();   // 순간 입력 = 사건 → RPC
            }
        }

        // ② 서버 : 받은 값을 믿지 않고 범위를 검사한 뒤 프로퍼티에 담는다
        if (IsServer) {
            move = Mathf.Clamp(netMove.Value, -1f, 1f);
            rotate = Mathf.Clamp(netRotate.Value, -1f, 1f);
            fire = netFire.Value;
        }
    }

    // 오너만 부를 수 있고, 서버에서 실행된다
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void ReloadRpc() {
        reload = true;
    }

    // reload 는 한 프레임만 true → 모든 Update 가 끝난 뒤 끄기
    private void LateUpdate() {
        if (IsServer) reload = false;
    }
}