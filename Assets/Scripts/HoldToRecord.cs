using UnityEngine;
using UnityEngine.EventSystems;

public class HoldToRecord : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public MedicalAssistant medicalAssistant;

    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log("Button Down - Start Recording");
        if (medicalAssistant != null)
        {
            medicalAssistant.StartRecording();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Debug.Log("Button Up - Stop Recording");
        if (medicalAssistant != null)
        {
            medicalAssistant.StopRecording();
        }
    }
}
