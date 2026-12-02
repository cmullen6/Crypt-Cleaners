using UnityEngine;

public class PersistantMusic : MonoBehaviour
{
    
    // definitively need to mess with so it reads specific scenes


    private void Awake()
    {

        GameObject[] musicObj = GameObject.FindGameObjectsWithTag("FightMusic");

        if (musicObj.Length > 1)
        {

            Destroy(this.gameObject);

        }


        DontDestroyOnLoad(this.gameObject);

    }

}