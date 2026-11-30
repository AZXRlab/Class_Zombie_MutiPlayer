using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;

// 내 캐릭터가 스폰되는 순간 씬의 Follow Cam 에 추적 대상으로 등록
public class PlayerCameraFollow : NetworkBehaviour 
{
    public override void OnNetworkSpawn() {
        if (!IsOwner) return;   // 사본 캐릭터는 카메라를 건드리지 않는다

        CinemachineCamera followCam = FindAnyObjectByType<CinemachineCamera>();
        if (followCam != null) {
            followCam.Target.TrackingTarget = transform;
        }
    }
}