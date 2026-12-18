using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class SceneLoader : MonoBehaviour
{
    public void ChangeScene(int s)
    {
        SceneManager.LoadScene(s, LoadSceneMode.Additive);
    }
    public void UnloadScene(string s)
    {
        SceneManager.UnloadSceneAsync(s);
    }
}
