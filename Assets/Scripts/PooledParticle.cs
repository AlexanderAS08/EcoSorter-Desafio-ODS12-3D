using System;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Sistema de partículas que vuelve solo a su Object Pool cuando termina
    /// (usa el callback OnParticleSystemStopped de Unity).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class PooledParticle : MonoBehaviour
    {
        private ParticleSystem system;
        private Action<PooledParticle> onFinished;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.stopAction = ParticleSystemStopAction.Callback;
        }

        /// <summary>Reproduce las partículas y avisa al pool cuando terminan.</summary>
        public void Play(Action<PooledParticle> finished)
        {
            onFinished = finished;
            if (system == null) system = GetComponent<ParticleSystem>();
            system.Clear(true);
            system.Play(true);
        }

        private void OnParticleSystemStopped()
        {
            Action<PooledParticle> done = onFinished;
            onFinished = null;
            if (done != null) done(this);
            else gameObject.SetActive(false);
        }
    }
}
