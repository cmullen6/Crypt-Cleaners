using Unity.Collections.Tests.CoreCLR.TestJobs;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class PersistantMusic : MonoBehaviour
{

    private int currentScene;

    public static PersistantMusic instance;

    private void Awake()
    {
        
        if (instance == null)
        {

            instance = this;
            DontDestroyOnLoad(gameObject);


        }
        else
        {

            Destroy(gameObject);

        }


    }

    private void Update()
    {

        currentScene = SceneManager.GetActiveScene().buildIndex;

        if (currentScene == 0 || currentScene == 1 || currentScene == 9 || currentScene == 13)
        {

            Destroy(this.gameObject);

        }

    }


}