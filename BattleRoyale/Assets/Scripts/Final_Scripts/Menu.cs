using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class Menu : MonoBehaviourPunCallbacks, ILobbyCallbacks
{
    // declared variables

    [Header("Screens")]
    public GameObject mainScreen;
    public GameObject loginScreen;
    public GameObject joinScreen;
    public GameObject lobbyScreen;

    [Header("Main Screen")]
    public Button playButton;
    public Button creditsButton;

    [Header("Login Screen")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    public Button signInButton;
    public Button createButton;
    public Button guestButton;
    public TextMeshProUGUI loginStatusText;

    private bool isAuthenticating = false;

    [Header("Join Screen")]
    public TMP_InputField roomCodeInput;
    public Button joinButton;
    public TMP_InputField roomNameInput;
    public Button createRoomButton;

    private string generatedRoomCode;

    [Header("Lobby Screen")]
    public Button startGameButton;
    public Button leaveLobbyButton;
    public TextMeshProUGUI playerListText;
    public TextMeshProUGUI roomInfoText;

    void Start()
    {
        // enable the cursor since we hide it when we play the game
        Cursor.lockState = CursorLockMode.None;

        Cursor.visible = true;

        // are we in a game?
        if (PhotonNetwork.InRoom)
        {
            // go to the lobby
            SetScreen(lobbyScreen);

            // make the room visible
            PhotonNetwork.CurrentRoom.IsVisible = true;
            PhotonNetwork.CurrentRoom.IsOpen = true;
        }
        else
        {
            SetScreen(mainScreen);
        }
    }

    void SetScreen (GameObject screen)
    {
        // disable all screens
        mainScreen.SetActive(false);
        loginScreen.SetActive(false);
        joinScreen.SetActive(false);
        lobbyScreen.SetActive(false);

        // enable the requested screen
        screen.SetActive(true);
    }

    // -------------------------------
    // -------- Main Screen ----------
    // -------------------------------

    public void OnPlayButton()
    {
        SetScreen(loginScreen);
    }

    public void OnCreditsButton()
    {
        Debug.Log("Credits button pressed.");
    }

    // -------------------------------
    // -------- Login Screen ---------
    // -------------------------------

    public void OnCreateAccountButton()
    {
        AuthenticateUser("register");
    }

    public void OnSignInButton()
    {
        AuthenticateUser("login");
    }

    public void OnGuestButton()
    {
        if (NetworkManager.instance == null)
        {
            loginStatusText.text = "Network manager not found.";
            return;
        }

        if (PhotonNetwork.IsConnected || NetworkManager.instance.isConnecting)
        {
            loginStatusText.text = "Already connected to Photon.";
            return;
        }

        if (isAuthenticating)
            return;

        isAuthenticating = true;
        loginStatusText.text = "Connecting as guest...";

        // NetworkManager handles guest connection
        NetworkManager.instance.ConnectAsGuest();
    }

    // -------------------------------
    // -------- Join Screen ----------
    // -------------------------------

    public void OnJoinButton()
    {
        if (NetworkManager.instance == null)
        {
            Debug.LogError("Network manager not found.");
            return;
        }

        string roomCode = roomCodeInput.text.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(roomCode))
        {
            Debug.LogWarning("Please enter a room code.");
            return;
        }

        if (roomCode.Length != 4)
        {
            Debug.LogWarning("Room codes must contain 4 letters.");
            return;
        }

        NetworkManager.instance.JoinRoom(roomCode);
    }

    public void OnCreateRoomButton()
    {
        if (NetworkManager.instance == null)
        {
            Debug.LogError("Network manager not found.");
            return;
        }

        string roomName = roomNameInput.text.Trim();

        if (string.IsNullOrWhiteSpace(roomName))
        {
            Debug.LogWarning("Please enter a room name.");
            return;
        }

        // Generate a random 4-letter room code
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        generatedRoomCode = "";

        for (int i = 0; i < 4; i++)
        {
            int randomIndex = UnityEngine.Random.Range(0, letters.Length);
            generatedRoomCode += letters[randomIndex];
        }

        Debug.Log("Generated Room Code: " + generatedRoomCode);

        // Create Photon room using generated code
        NetworkManager.instance.CreateRoom(roomName, generatedRoomCode);
    }

    // -------------------------------
    // -------- Lobby Screen ---------
    // -------------------------------

    public override void OnJoinedRoom()
    {
        Debug.Log("Sucessfully joined room: " + PhotonNetwork.CurrentRoom.Name);

        SetScreen(lobbyScreen);
        UpdateLobbyUI();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log("Player joined the rooom: " + newPlayer.NickName);
        UpdateLobbyUI();
    }

    public override void OnPlayerLeftRoom (Player otherPlayer)
    {
        Debug.Log("Player left the room: " + otherPlayer.NickName);
        UpdateLobbyUI();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        UpdateLobbyUI();
    }

    void UpdateLobbyUI()
    {
        if (!PhotonNetwork.InRoom)
            return;

        // only host can start the game
        startGameButton.interactable = PhotonNetwork.IsMasterClient;
        playerListText.text = "";

        foreach(Player player in PhotonNetwork.PlayerList)
            playerListText.text += player.NickName + "\n";
        
        object customRoomName;

        if (PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue("RoomName", out customRoomName))
        {
            roomInfoText.text = "<b>Room Name</b>\n" + customRoomName.ToString() + "\n\n<b>Room Code</b>\n" + PhotonNetwork.CurrentRoom.Name;
        }
    }

    public void OnStartGameButton()
    {
        if (NetworkManager.instance == null)
        {
            Debug.LogError("Network manager not found.");
            return;
        }

        if (!PhotonNetwork.IsMasterClient)
            return;

        NetworkManager.instance.StartGame();
    }

    public void OnLeaveLobbyButton()
    {
        if (NetworkManager.instance == null)
        {
            Debug.LogError("Network manager not found.");
            return;
        }

        NetworkManager.instance.LeaveRoom();
        SetScreen(joinScreen);
    }

    // -------------------------------
    // -------- Host Controls --------
    // -------------------------------

    // map selection
    // speed set?

    // -------------------------------
    // ------- Authentication --------
    // -------------------------------

    void AuthenticateUser(string action)
    {
        // remove unncessary spacing
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;

        // checks if space is empty
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            loginStatusText.text = "Please enter a username and password.";
            return;
        }

        if (NetworkManager.instance == null)
        {
            loginStatusText.text = "Network manager not found.";
            return;
        }

        if (PhotonNetwork.IsConnected || NetworkManager.instance.isConnecting)
        {
            loginStatusText.text = "Already connected to Photon.";
            return;
        }

        // checks whether an authentication request is running
        if (isAuthenticating)
            return;

        isAuthenticating = true;

        if (action == "register")
            loginStatusText.text = "Creating account...";
        else
            loginStatusText.text = "Signing in...";

        NetworkManager.instance.ConnectWithAccount(username, password, action);
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log("Successfully connected to Photon Master Server.");
        isAuthenticating = false; // marks authentication as completed

        if (PhotonNetwork.NickName.StartsWith("Guest_"))
            loginStatusText.text = "Connected as guest!";
        else
            loginStatusText.text = "Login successful!";

        Debug.Log("Connected username: " + PhotonNetwork.NickName);
        SetScreen(joinScreen);
    }

    public override void OnCustomAuthenticationFailed(string debugMessage)
    {
        Debug.LogError("Authentication failed: " + debugMessage);
        isAuthenticating = false;
        loginStatusText.text = "Invalid username or password.";
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning("Disconnected from Photon: " + cause);
        isAuthenticating = false;

        if (loginStatusText != null)
        {
            loginStatusText.text = "Connection failed: " + cause;
        }
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("Successfully joined Photon lobby!");
    }
}
