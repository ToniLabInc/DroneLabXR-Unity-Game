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
    
    // The actual Socket.IO Client
    private SocketIO client; 

    public async void StartChat()
    {
        if (string.IsNullOrEmpty(SessionManager.RoomKey))
        {
            Debug.LogError("Cannot start chat: RoomKey is missing!");
            return;
        }

        string chatUrl = NetworkConfig.ChatUrl;
        Debug.Log("[ChatManager] Connecting to Socket.IO Chat at: " + chatUrl);

        // 1. Initialize the Socket.IO client using the specific options from the example
        client = new SocketIO(chatUrl, new SocketIOOptions
        {
            EIO = EngineIO.V4, 
            Transport = SocketIOClient.Transport.TransportProtocol.WebSocket
        });

        // 2. Setup the "Connected" Listener (Join the room)
        client.OnConnected += async (sender, e) =>
        {
            Debug.Log("[ChatManager] Connected! Joining room...");

            // Create the dictionary exactly as requested by unity_example.cs
            var joinData = new Dictionary<string, string>
            {
                { "room", SessionManager.RoomKey },
                { "username", AuthManager.LearnerEmail }, // Dynamic player name
                { "token", AuthManager.AccessToken }      // Authentication
            };

            await client.EmitAsync("join", joinData);
        };

        // 3. Setup the "Message Received" Listener (Background Thread)
        client.On("message", response =>
        {
            try
            {
                // Parse the JSON data received from the backend safely
                var data = response.GetValue<System.Collections.Generic.Dictionary<string, object>>();
                
                string incomingMessage = null;
                if (data.ContainsKey("msg") && data["msg"] != null) incomingMessage = data["msg"].ToString();
                else if (data.ContainsKey("message") && data["message"] != null) incomingMessage = data["message"].ToString();
                
                if (!string.IsNullOrEmpty(incomingMessage))
                {
                    string senderStr = data.ContainsKey("sender") && data["sender"] != null ? data["sender"].ToString() : "";
                    string formattedMessage = string.IsNullOrEmpty(senderStr) ? incomingMessage : $"{senderStr}: {incomingMessage}";
                    
                    // CRITICAL: Queue it safely! DO NOT touch chatDisplay.text here!
                    messageQueue.Enqueue(formattedMessage);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[ChatManager] Failed to parse incoming message: " + e.Message);
            }
        });

        // 4. Trigger the Connection
        try
        {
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
        // Check if the background thread has put any new messages in the box
        while (messageQueue.TryDequeue(out string safeMessage))
        {
            // Draw it on the Wrist UI, adding it to a new line
            if (chatDisplay != null)
            {
                chatDisplay.text += "\n" + safeMessage;
            }
            
            // Optional: Trigger a controller vibration here!
        }
    }

    private void OnDestroy()
    {
        // Always clean up your socket connection when leaving the scene
        if (client != null)
        {
            client.DisconnectAsync();
            client.Dispose();
        }
    }

    // ---------------------------------------------------------
    // OPTIONAL: SENDING MESSAGES (From Quick-Reply Buttons)
    // ---------------------------------------------------------
    public async void SendQuickReply(string messageText)
    {
        if (client == null || !client.Connected) return;

        var messageData = new Dictionary<string, string>
        {
            { "room", SessionManager.RoomKey },
            { "username", AuthManager.LearnerEmail },
            { "token", AuthManager.AccessToken },
            { "msg", messageText }
        };

        await client.EmitAsync("send_message", messageData);
        
        // Add it to our own screen so we see what we sent
        messageQueue.Enqueue($"Me: {messageText}");
    }
}