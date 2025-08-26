using UnityEngine;
using TMPro;

public class ChatUIManager : MonoBehaviour
{
    public Transform contentPanel;         // Assign ChatScrollView/Viewport/Content
    public GameObject chatBubblePrefab;    // Assign ChatBubble prefab

    public void AddMessage(string sender, string message, Color color)
    {
        GameObject bubble = Instantiate(chatBubblePrefab, contentPanel);
        ChatBubbleController controller = bubble.GetComponent<ChatBubbleController>();
        if (controller != null)
        {
            controller.SetMessage($"{sender}: {message}", color);
        }
        // Adjust the UI position after creation
        RectTransform rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.localPosition = new Vector3(0f,2f,20f);
        }
    }

}
