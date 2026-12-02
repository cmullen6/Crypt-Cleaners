using UnityEngine;
using System.Collections;

public class AudioQue : MonoBehaviour
{

    public AudioSource audioSourceIntro;
    public AudioSource audioSourceLoop;
    private bool startedLoop;

    void FixedUpdate()
    {

        if (!audioSourceIntro.isPlaying && !startedLoop)
        {

            audioSourceLoop.Play();

            startedLoop = true;

        }

    }

}