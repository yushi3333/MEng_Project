// ChatBubble.cs
using UnityEngine;
using TMPro;

public class ChatBubbleController : MonoBehaviour
{
    public TextMeshProUGUI messageText;

    public void SetMessage(string message, Color color)
    {
        if (messageText != null)
        {
            messageText.text = message;
            messageText.color = color;
        }
        else
        {
            Debug.LogError("MessageText is not assigned!");
        }
    }
}
