using Unity.Netcode;
using UnityEngine;

// 임시 접속 버튼 — 14주차에 세션(Relay) UI로 교체한다
public class NetworkStartUI : MonoBehaviour 
{
    private void OnGUI() 
    {
        GUILayout.BeginArea(new Rect(10, 10, 260, 120));
        NetworkManager nm = NetworkManager.Singleton;

        // 씬에 NetworkManager 가 없거나 꺼져 있으면 안내만 표시하고 끝낸다 (없으면 아래 줄에서 NullReferenceException)
        if (nm == null) 
        {
            GUILayout.Label("NetworkManager not found in scene");
            GUILayout.EndArea();
            return;
        }

        if (!nm.IsClient && !nm.IsServer) 
        {
            // 아직 아무 것도 시작하지 않은 상태
            if (GUILayout.Button("Start Host")) nm.StartHost();
            if (GUILayout.Button("Start Client")) nm.StartClient();
        } 
        else 
        {
            // 시작한 뒤에는 내 역할과 번호를 표시
            string mode = nm.IsHost ? "Host" : nm.IsServer ? "Server" : "Client";
            GUILayout.Label($"Mode : {mode}   LocalClientId : {nm.LocalClientId}");
        }
        GUILayout.EndArea();
    }
}
