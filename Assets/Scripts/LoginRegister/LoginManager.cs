using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using System.Collections;
using TMPro;

public class LoginManager : MonoBehaviour
{
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    
    private string serverURL = "https://metaquestprojectbackend.onrender.com/api"; 

    public void OnLogin()
    {
        StartCoroutine(Login());
    }

    public void OnRegister()
    {
        StartCoroutine(Register());
    }

    IEnumerator Login()
    {
        string json = JsonUtility.ToJson(new AuthData
        {
            username = usernameInput.text,
            password = passwordInput.text
        });

        UnityWebRequest req = new UnityWebRequest($"{serverURL}/login", "POST");
        byte[] body = System.Text.Encoding.UTF8.GetBytes(json);
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            
            Debug.Log("Login failed");

        }
        else
        {
            
            PlayerPrefs.SetString("username", usernameInput.text);
            PlayerPrefs.Save();
            SceneManager.LoadScene("MedicalScene"); // Load main assistant scene
            Debug.Log("Loading MedicalScene...");
        }
    }

    IEnumerator Register()
    {
        string json = JsonUtility.ToJson(new AuthData
        {
            username = usernameInput.text,
            password = passwordInput.text
        });

        UnityWebRequest req = new UnityWebRequest($"{serverURL}/register", "POST");
        byte[] body = System.Text.Encoding.UTF8.GetBytes(json);
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();
        /*
        if (req.result != UnityWebRequest.Result.Success)
            //statusText.text = "Register failed: " + req.error;
        else
            //statusText.text = "Registered!";
        */
    }

    [System.Serializable]
    public class AuthData
    {
        public string username;
        public string password;
    }
}
