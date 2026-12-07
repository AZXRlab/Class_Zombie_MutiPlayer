using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

// 방 만들기, 코드로 참가, 게임 시작
public class SessionLobbyUI : MonoBehaviour
{
    public string gameSceneName = "ZWorld";
    public int maxPlayers = 4;

    private ISession session;
    private string sessionName = "Zombie Room";
    private string joinCode = "";
    private string status = "Initializing...";
    private bool busy = true;

    // 1. 초기화 + 2. 익명 인증
    private async void Start()
    {
        try
        {
            var options = new InitializationOptions();
            // MPPM 창마다 다른 계정
            options.SetProfile("Player" + UnityEngine.Random.Range(0, 100000));
            await UnityServices.InitializeAsync(options);
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            status = "Signed in : " + AuthenticationService.Instance.PlayerId;
        }
        catch (Exception e)
        {
            status = "Init failed : " + e.Message;
        }
        busy = false;
    }

    // 공통 처리 : 진행 중 표시 + 예외 처리
    private async Task Run(Func<Task> action, string busyMessage)
    {
        busy = true;
        status = busyMessage;
        try
        {
            await action();
        }
        catch (Exception e)
        {
            status = "Failed : " + e.Message;
        }
        busy = false;
    }

    // 3,4. 방 만들기 -> Relay 할당 + 참가 코드 + StartHost 까지 자동
    private Task CreateSession() => Run(async () =>
    {
        var options = new SessionOptions
        {
            Name = sessionName,
            MaxPlayers = maxPlayers,
            IsPrivate = false   // 공개 방 - 참가는 코드로
        }.WithRelayNetwork();
        session = await MultiplayerService.Instance.CreateSessionAsync(options);
        status = "Room created. Join code : " + session.Code;
    }, "Creating room...");

    // 참가 코드로 참가 -> StartClient까지 자동
    private Task JoinByCode() => Run(async () =>
    {
        session = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode.Trim());
        status = "Joined : " + session.Name;
    }, "Joining...");

    // 5. 호스트만 : 모든 참가자를 게임 씬으로
    private void StartGame()
    {
        var sceneManager = NetworkManager.Singleton.SceneManager;
        sceneManager.OnLoadComplete -= PlayerSpawner.OnLoadComplete; // 두번 연결되는 것을 방지
        sceneManager.OnLoadComplete += PlayerSpawner.OnLoadComplete; // 씬을 넘기기 전에 미리 연결
        sceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(20, 20, 380, 520));
        GUILayout.Label(status);

        if (!busy && session == null)
        {
            sessionName = GUILayout.TextField(sessionName);
            if (GUILayout.Button("Create Room")) _ = CreateSession();
            GUILayout.Space(10);

            joinCode = GUILayout.TextField(joinCode);
            if (GUILayout.Button("Join by Code")) _ = JoinByCode();
        }
        else if (!busy && session != null)
        {
            GUILayout.Label($"Room : {session.Name}     code : {session.Code}");
            GUILayout.Label($"Players : {session.PlayerCount} / {session.MaxPlayers}");

            if (session.IsHost)
            {
                if (GUILayout.Button("Start Game")) StartGame();
            }
            else
            {
                GUILayout.Label("Waiting for host...");
            }
        }
        GUILayout.EndArea();
    }
}