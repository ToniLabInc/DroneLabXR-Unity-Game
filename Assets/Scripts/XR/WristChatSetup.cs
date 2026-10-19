using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Automatically establishes and configures a wrist-mounted chat interface on the VR player's left controller.
/// Attaches to the XR Origin root and dynamically instantiates a world-space UI canvas on the Left Controller
/// hierarchy if one does not already exist, automatically wiring it to <see cref="ChatManager"/>.
/// </summary>
public class WristChatSetup : MonoBehaviour
{
    /// <summary>
    /// Unity Start callback. Finds the Left Controller, generates the wrist canvas UI, and binds the chat display.
    /// </summary>
    private void Start()
    {
        // Check if Canvas_WristChat already exists (e.g. in Variant Variant prefab)
        Transform existingChat = FindDeepChild(transform, "Canvas_WristChat");
        if (existingChat != null)
        {
            Debug.Log("[WristChatSetup] Canvas_WristChat already exists. Skipping creation.");
            // Still wire up the ChatManager in case it's not connected
            TextMeshProUGUI existingDisplay = existingChat.GetComponentInChildren<TextMeshProUGUI>();
            if (existingDisplay != null) WireChatManager(existingDisplay);
            return;
        }

        // Find the Left Controller in the XR Origin hierarchy
        Transform leftController = FindDeepChild(transform, "Left Controller");
        if (leftController == null)
        {
            Debug.LogWarning("[WristChatSetup] Left Controller not found!");
            return;
        }

        // Create Canvas_WristChat
        GameObject canvasObj = new GameObject("Canvas_WristChat");
        canvasObj.transform.SetParent(leftController, false);
        
        RectTransform canvasRect = canvasObj.AddComponent<RectTransform>();
        canvasRect.localPosition = new Vector3(0, 0, -0.1f);
        canvasRect.localRotation = Quaternion.Euler(45f, 0f, 0f);
        canvasRect.localScale = new Vector3(0.001f, 0.001f, 0.001f);
        canvasRect.sizeDelta = new Vector2(400, 250);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        // Create Image_Background
        GameObject bgObj = new GameObject("Image_Background");
        bgObj.transform.SetParent(canvasObj.transform, false);

        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        RawImage bg = bgObj.AddComponent<RawImage>();
        bg.color = new Color(0.05f, 0.05f, 0.12f, 0.9f);

        // Create Text_ChatDisplay
        GameObject textObj = new GameObject("Text_ChatDisplay");
        textObj.transform.SetParent(canvasObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = new Vector2(-20, -20); // 10px padding on all sides

        TextMeshProUGUI chatText = textObj.AddComponent<TextMeshProUGUI>();
        chatText.text = "";
        chatText.fontSize = 20;
        chatText.enableAutoSizing = true;
        chatText.fontSizeMin = 12;
        chatText.fontSizeMax = 24;
        chatText.alignment = TextAlignmentOptions.TopLeft;
        chatText.overflowMode = TextOverflowModes.Page;
        chatText.margin = new Vector4(10, 5, 10, 5);

        // Wire up ChatManager
        WireChatManager(chatText);

        Debug.Log("[WristChatSetup] Created wrist chat canvas on Left Controller.");
    }

    /// <summary>
    /// Locates the active <see cref="ChatManager"/> via the <see cref="ServiceLocator"/> and links the specified text component.
    /// </summary>
    /// <param name="chatDisplay">The TextMeshProUGUI element where incoming mission comms should render.</param>
    private void WireChatManager(TextMeshProUGUI chatDisplay)
    {
        if (ServiceLocator.TryGet<ChatManager>(out var chatManager) && chatManager.chatDisplay == null)
        {
            chatManager.chatDisplay = chatDisplay;
            Debug.Log("[WristChatSetup] Wired ChatManager.chatDisplay.");
        }
    }

    /// <summary>
    /// Recursively searches the transform hierarchy for a child GameObject by name.
    /// </summary>
    /// <param name="parent">Root transform to begin searching from.</param>
    /// <param name="name">Target name of the child transform.</param>
    /// <returns>The matching child <see cref="Transform"/>, or <c>null</c> if not found.</returns>
    private Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeepChild(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
