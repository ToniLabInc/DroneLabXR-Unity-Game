using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;

// The required libraries explicitly stated in the unity_example.cs
using SocketIOClient;
// using SocketIOClient.Newtonsoft.Json; // Uncomment if your specific version requires this

/// <summary>
/// Manages real-time bidirectional mission text communication using Socket.IO v4.
/// Marshals background socket packets into a thread-safe queue for UI presentation on the VR wrist display.
/// </summary>
public class ChatManager : MonoBehaviour
{
    /// <summary>
    /// Singleton instance accessor.
    /// </summary>
    public static ChatManager Instance { get; private set; }

    /// <summary>
    /// TextMeshPro UI component mounted to the player's VR wrist for displaying incoming and outgoing comms.
    /// </summary>
    [Header("Wrist UI")]
    [Tooltip("Drag the Text_ChatDisplay from your Left Hand here")]
    public TextMeshProUGUI chatDisplay;

    /// <summary>
    /// Sets singleton instance.
    /// </summary>
    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Registers this service with the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnEnable()
    {
        ServiceLocator.Register<ChatManager>(this);
    }

    /// <summary>
    /// Unregisters this service from the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnDisable()
    {
        ServiceLocator.Unregister<ChatManager>();
    }

    // The thread-safe queue. Socket.IO runs in the background, Unity UI runs in the foreground.
    /// <summary>Thread-safe message FIFO queue buffering messages from background socket threads to the Unity main thread.</summary>
    private System.Collections.Concurrent.ConcurrentQueue<string> messageQueue = new System.Collections.Concurrent.ConcurrentQueue<string>();
    /// <summary>Rolling buffer of currently displayed text lines capped at 20 lines.</summary>
    private List<string> displayedLines = new List<string>();
    
    // The actual Socket.IO Client
    /// <summary>Managed Socket.IO client instance.</summary>
    private SocketIO client; 

    /// <summary>
    /// Synchronous fire-and-forget wrapper to begin connecting and listening on the chat channel.
    /// </summary>
    public void StartChat()
    {
        _ = StartChatAsync();
    }

    /// <summary>
    /// Asynchronously connects to the Socket.IO v4 server and joins the room matching the active session room key.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public async Task StartChatAsync()
    {
        try
        {
            if (string.IsNullOrEmpty(SessionManager.RoomKey))
            {
                Debug.LogError("[ChatManager] Cannot start chat: RoomKey is missing!");
                return;
            }

            string chatUrl = NetworkConfig.ChatUrl;
            Debug.Log("[ChatManager] Connecting to Socket.IO Chat at: " + chatUrl);

            // 1. Initialize the Socket.IO client
            var options = new SocketIOOptions
            {
                EIO = EngineIO.V4, 
                Transport = SocketIOClient.Transport.TransportProtocol.WebSocket
            };

            if (!string.IsNullOrEmpty(AuthManager.AccessToken))
            {
                options.Auth = new Dictionary<string, string> { { "token", AuthManager.AccessToken } };
            }

            client = new SocketIO(chatUrl, options);

            // 2. Setup the "Connected" Listener (Join the room)
            client.OnConnected += async (sender, e) =>
            {
                Debug.Log("[ChatManager] Connected! Joining room " + SessionManager.RoomKey);

                var joinData = new Dictionary<string, string>
                {
                    { "room", SessionManager.RoomKey },
                    { "token", AuthManager.AccessToken }
                };

                await client.EmitAsync("join", joinData);
            };

            // 3. Setup Disconnected Listener
            client.OnDisconnected += (sender, e) =>
            {
                Debug.LogWarning("[ChatManager] Disconnected from chat.");
                messageQueue.Enqueue("Comms Lost.");
            };

            // 4. Setup Chat Error Listener
            client.On("chat_error", response =>
            {
                try
                {
                    var data = response.GetValue<Dictionary<string, object>>();
                    if (data != null && data.ContainsKey("error") && data["error"] != null)
                    {
                        Debug.LogWarning($"[ChatManager] Server error: {data["error"]}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError("[ChatManager] Failed to parse chat_error: " + ex.Message);
                }
            });

            // 5. Setup the "Message Received" Listener (Background Thread)
            client.On("message", response =>
            {
                try
                {
                    var data = response.GetValue<Dictionary<string, object>>();
                    if (data == null) return;
                    
                    string incomingMessage = null;
                    if (data.ContainsKey("msg") && data["msg"] != null) incomingMessage = data["msg"].ToString();
                    else if (data.ContainsKey("text") && data["text"] != null) incomingMessage = data["text"].ToString();
                    else if (data.ContainsKey("message") && data["message"] != null) incomingMessage = data["message"].ToString();
                    
                    if (!string.IsNullOrEmpty(incomingMessage))
                    {
                        // CRITICAL: Queue it safely! DO NOT touch chatDisplay.text here!
                        messageQueue.Enqueue(incomingMessage);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError("[ChatManager] Failed to parse incoming message: " + e.Message);
                }
            });

            // 6. Trigger the Connection
            await client.ConnectAsync();
            
            // Initial setup text for the player
            if (chatDisplay != null)
            {
                chatDisplay.text = "Comms Online.\nConnecting...";
            }

            // Clear the initial system gibberish after 2 seconds
            StartCoroutine(ClearInitialMessages());
        }
        catch (Exception e)
        {
            Debug.LogError($"[ChatManager] Connection error: {e.Message}");
            if (chatDisplay != null) chatDisplay.text = "Comms Error.";
        }
    }

    // ---------------------------------------------------------
    // Clear initial connection spam after a short delay
    // ---------------------------------------------------------
    /// <summary>
    /// Coroutine clearing temporary connection status text from the wrist display after 2 seconds.
    /// </summary>
    /// <returns>IEnumerator for coroutine delay.</returns>
    private IEnumerator ClearInitialMessages()
    {
        yield return new WaitForSeconds(2f);

        displayedLines.Clear();
        if (chatDisplay != null)
        {
            chatDisplay.text = "";
        }
    }

    // ---------------------------------------------------------
    // THE SAFE ZONE (Main Thread)
    // ---------------------------------------------------------
    /// <summary>
    /// Main thread update loop dequeuing messages from the background socket queue and updating the UI display.
    /// </summary>
    private void Update()
    {
        bool updated = false;

        // Check if the background thread has put any new messages in the box
        while (messageQueue.TryDequeue(out string safeMessage))
        {
            displayedLines.Add(safeMessage);
            while (displayedLines.Count > 20)
            {
                displayedLines.RemoveAt(0);
            }
            updated = true;
        }

        if (updated && chatDisplay != null)
        {
            chatDisplay.text = string.Join("\n", displayedLines);
            VRHapticFeedback.WristNotification();
        }
    }

    /// <summary>
    /// Disconnects from the Socket.IO server and disposes socket client resources.
    /// </summary>
    public void StopChat()
    {
        try
        {
            if (client != null)
            {
                if (client.Connected)
                {
                    client.DisconnectAsync();
                }
                client.Dispose();
                client = null;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ChatManager] Error during StopChat: {ex.Message}");
        }
    }

    /// <summary>
    /// Cleans up singleton instance and halts chat sockets on destroy.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        StopChat();
    }

    // ---------------------------------------------------------
    // OPTIONAL: SENDING MESSAGES (From Quick-Reply Buttons)
    // ---------------------------------------------------------
    /// <summary>
    /// Synchronous fire-and-forget wrapper for VR quick-reply buttons.
    /// </summary>
    /// <param name="messageText">Preset message text to emit.</param>
    public void SendQuickReply(string messageText)
    {
        _ = SendQuickReplyAsync(messageText);
    }

    /// <summary>
    /// Asynchronously emits a quick-reply message payload to the active room.
    /// </summary>
    /// <param name="messageText">The message content to emit.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public async Task SendQuickReplyAsync(string messageText)
    {
        try
        {
            if (client == null || !client.Connected) return;

            var messageData = new Dictionary<string, string>
            {
                { "room", SessionManager.RoomKey },
                { "token", AuthManager.AccessToken },
                { "msg", messageText }
            };

            await client.EmitAsync("send_message", messageData);
            
            // Add it to our own screen so we see what we sent
            string myName = !string.IsNullOrEmpty(AuthManager.DisplayName) ? AuthManager.DisplayName : "Me";
            messageQueue.Enqueue($"{myName}: {messageText}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[ChatManager] Error sending quick reply: {e.Message}");
        }
    }
}