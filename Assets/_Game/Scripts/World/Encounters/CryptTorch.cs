using UnityEngine;
namespace Game
{
    public sealed class CryptTorch:MonoBehaviour
    {
        public Light fireLight;
        public ParticleSystem fire;
        public AudioSource crackle;
        public float phase;
        float clock;
        public void Simulate(float dt,bool audible)
        {
            clock+=dt;
            fireLight.intensity=3.1f+Mathf.Sin(clock*11.3f+phase)*.25f+Mathf.Sin(clock*19.7f+phase*3)*.16f;
            if(crackle){if(audible&&!crackle.isPlaying)crackle.Play();else if(!audible&&crackle.isPlaying)crackle.Stop();}
        }
        public void SetPaused(bool paused)
        {
            if(fire){if(paused)fire.Pause();else fire.Play();}
            if(crackle){if(paused)crackle.Pause();else crackle.UnPause();}
        }
    }
}
