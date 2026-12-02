using UnityEngine;
using UnityEngine.SceneManagement;

public class PersistantMusic : MonoBehaviour
{

    // definitively need to mess with so it reads specific scenes


    private int currentScene;


    private void Update()
    {

        currentScene = SceneManager.GetActiveScene().buildIndex;

    }


    private void Awake()
    {

        GameObject[] musicObj = GameObject.FindGameObjectsWithTag("FightMusic");
        /*
        if (musicObj.Length > 7)
        {

            Destroy(this.gameObject);

        }
        */


        if (currentScene == 0 || currentScene == 1 || currentScene == 9)
        {

            Destroy(this.gameObject);

        }


        DontDestroyOnLoad(this.gameObject);

    }

}