
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    public static NetworkManager instance;

    [Header("Network Settings")]
    public int maxPlayers = 10;

    public bool isConnectedToMaster = false;
    public bool isConnectedToLobby = false;

    // tracks whether the player is connecting
    public bool isConnecting = false;

    void Awake ()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        PhotonNetwork.AutomaticallySyncScene = true;
    }

    void Start()
    {
        // connection is initiated by the login or guest system
        // no automatic connection
    }

    public void ConnectAsGuest()
    {
        if (PhotonNetwork.IsConnected || isConnecting)
            return;

        // takes first 3 characters generated
        string guestName = "Guest_" + Guid.NewGuid().ToString("N").Substring(0,3);
        PhotonNetwork.NickName = guestName; // sets nickname to generated guest name
        PhotonNetwork.AuthValues = new AuthenticationValues(guestName); // no login needed

        isConnecting = true;

        Debug.Log("Connecting as guest: " + guestName);
        PhotonNetwork.ConnectUsingSettings();
    }

    public void ConnectWithAccount(string username, string password, string action)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Debug.LogWarning("Username and password cannot be empty.");
            return;
        }

        if (action != "login" && action != "register")
        {
            Debug.LogWarning("Invalid authentication action.");
            return;
        }

        if (PhotonNetwork.IsConnected || isConnecting)
        {
            Debug.LogWarning("Already connected or connecting to Photon.");
            return;
        }

        isConnecting = true;

        PhotonNetwork.NickName = username;

        // create new authentication object
        AuthenticationValues authValues = new AuthenticationValues();
        authValues.AuthType = CustomAuthenticationType.Custom;

        // creates a dictionary with authentication info
        Dictionary<string, object> authData = new Dictionary<string, object>();

        authData.Add("action", action);
        authData.Add("username", username);
        authData.Add("password", password);

        // sends the dictionary as POST data
        authValues.SetAuthPostData(authData);

        PhotonNetwork.AuthValues = authValues;

        Debug.Log(action == "register" ? "Creating account..." : "Signing in...");

        PhotonNetwork.ConnectUsingSettings();
    }

    public override void OnConnectedToMaster()
    {
        isConnecting = false;
        isConnectedToMaster = true;

        Debug.Log("We've connected to the master server!");
        Debug.Log("Connected username: " + PhotonNetwork.NickName);

        if (!PhotonNetwork.InLobby && !PhotonNetwork.InRoom)
        {
            PhotonNetwork.JoinLobby();
        }
    }

    public override void OnJoinedLobby()
    {
        isConnectedToLobby = true;
        Debug.Log("Successfully joined the Photon Lobby!");
    }

    public override void OnCustomAuthenticationFailed(string debugMessage)
    {
        Debug.LogError("Authentication failed: " + debugMessage);

        isConnecting = false;
        isConnectedToMaster = false;
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning("Disconnected from Photon: " + cause);

        isConnecting = false;
        isConnectedToMaster = false;
        isConnectedToLobby = false;
    }

    // ROOM CREATION

    public void CreateRoom(string roomName, string roomCode)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogError("Not connected to Photon.");
            return;
        }

        if (PhotonNetwork.NetworkClientState != ClientState.JoinedLobby)
        {
            Debug.LogError("You must be in the Photon lobby.");
            return;
        }

        if (string.IsNullOrWhiteSpace(roomName) || string.IsNullOrWhiteSpace(roomCode))
        {
            Debug.LogError("Room name or room code is empty.");
            return;
        }

        // Store custom room name in room properties
        RoomOptions options = new RoomOptions
        {
            MaxPlayers = (byte)maxPlayers, IsVisible = true, IsOpen = true,

            CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
                {
                    { "RoomName", roomName.Trim() }
                }
        };

        // generated code
        PhotonNetwork.CreateRoom(roomCode.Trim(), options);
    }

    public override void OnCreatedRoom()
    {
        Debug.Log("Room created successfully: " + PhotonNetwork.CurrentRoom.Name);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError("Room creation failed: " + message);
    }

    // ROOM JOIN

    public void JoinRoom(string roomName)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("Photon is not connected and ready.");
            return;
        }

        if (string.IsNullOrWhiteSpace(roomName))
        {
            Debug.LogWarning("Room name cannot be empty.");
            return;
        }

        PhotonNetwork.JoinRoom(roomName.Trim());
    }

    public override void OnJoinedRoom()
    {
        Debug.Log(
            "Successfully joined room: " +
            PhotonNetwork.CurrentRoom.Name);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError("Room joining failed: " + message);
    }

    public void LeaveRoom()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
    }

    public override void OnLeftRoom()
    {
        Debug.Log("Successfully left the room.");
    }

    // ROOM INFO

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        Debug.Log("Photon sent a room list update.");
        Debug.Log("Rooms in this update: " + roomList.Count);

        foreach (RoomInfo room in roomList)
        {
            Debug.Log("Room name: " + room.Name);
            Debug.Log("Visible: " + room.IsVisible);
            Debug.Log("Open: " + room.IsOpen);
            Debug.Log("Players: " + room.PlayerCount);
            Debug.Log("-------------------------");
        }
    }

    // PLAYER INFO

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log("Player joined the room: " + newPlayer.NickName);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log("Player left the room: " + otherPlayer.NickName);

        if (GameManager.instance != null)
        {
            GameManager.instance.alivePlayers = Mathf.Max(0, GameManager.instance.alivePlayers - 1);

            if (GameUI.instance != null)
            {
                GameUI.instance.UpdatePlayerInfoText();
            }

            if (PhotonNetwork.IsMasterClient)
            {
                GameManager.instance.CheckWinCondition();
            }
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log("New Master Client: " + newMasterClient.NickName);
    }

    public void StartGame()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (!PhotonNetwork.IsMasterClient)
            return;

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        photonView.RPC("ChangeScene", RpcTarget.All, "Game");
    }

    [PunRPC]
    public void ChangeScene(string sceneName)
    {
        PhotonNetwork.LoadLevel(sceneName);
    }
}
