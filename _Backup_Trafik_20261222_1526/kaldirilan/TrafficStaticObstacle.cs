using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Park halindeki (hareketsiz) araci trafik AI'sina "duran engel" olarak tanitir.
    /// Boylece rota/roam araclari onlarin icinden gecmez, onunde durur.
    /// </summary>
    public sealed class TrafficStaticObstacle : MonoBehaviour
    {
        private TrafficAgentRegistry.Agent _agent;

        private void OnEnable()
        {
            if (_agent == null) _agent = TrafficAgentRegistry.Register(transform, true);
            if (_agent != null) _agent.Speed = 0f;
        }

        private void OnDisable()
        {
            TrafficAgentRegistry.Unregister(_agent);
            _agent = null;
        }
    }
}
