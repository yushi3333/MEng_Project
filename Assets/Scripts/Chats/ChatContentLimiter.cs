using UnityEngine;
using UnityEngine.UI;

public class ChatContentLimiter : MonoBehaviour
{
    public RectTransform contentRect;
    
    

    void Update()
    {
       
        // Only clean up if over height
        while ( contentRect.childCount > 6)
        {
            // Remove the oldest child (at index 0)
            Destroy(contentRect.GetChild(0).gameObject);
            Destroy(contentRect.GetChild(1).gameObject);              
            // so wait until next frame to recheck height
            break; // Exit the loop and let Update run again next frame
        }
        
    }

   
}
