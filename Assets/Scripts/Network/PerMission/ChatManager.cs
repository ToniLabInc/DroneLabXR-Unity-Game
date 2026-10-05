using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// The required libraries explicitly stated in the unity_example.cs
using SocketIOClient;
// using SocketIOClient.Newtonsoft.Json; // Uncomment if your specific version requires this

public class ChatManager : MonoBehaviour
{
    [Header("Wrist UI")]
    [Tooltip("Drag the Text_ChatDisplay from your Left Hand here")]
    public TextMeshProUGUI chatDisplay;

    // The thread-safe queue. Socket.IO runs in the background, Unity UI runs in the foreground.
    private System.Collections.Concurrent.ConcurrentQueue<string> messageQueue = new System.Collections.Concurrent.ConcurrentQueue<string>();
    private List<string> displayedLines = new List<string>();
    
    // The actual Socket.IO Client
    private SocketIO client; 

    public async void StartChat()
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

    private void OnDestroy()
    {
        StopChat();
    }

    // ---------------------------------------------------------
    // OPTIONAL: SENDING MESSAGES (From Quick-Reply Buttons)
    // ---------------------------------------------------------
    public async void SendQuickReply(string messageText)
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