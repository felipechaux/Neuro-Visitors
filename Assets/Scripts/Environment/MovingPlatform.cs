using UnityEngine;

namespace NeuroVisitors.Environment
{
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Transform startPoint;
        [SerializeField] private Transform endPoint;
        [SerializeField] private float speed = 2f;
        [SerializeField] private float waitTime = 1f;

        private Vector3 _targetPos;
        private float _waitCounter;
        private bool _isWaiting;

        private void Start()
        {
            _targetPos = endPoint.position;
        }

        private void Update()
        {
            if (_isWaiting)
            {
                _waitCounter -= Time.deltaTime;
                if (_waitCounter <= 0) _isWaiting = false;
                return;
            }

            transform.position = Vector3.MoveTowards(transform.position, _targetPos, speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, _targetPos) < 0.01f)
            {
                _targetPos = (_targetPos == endPoint.position) ? startPoint.position : endPoint.position;
                _isWaiting = true;
                _waitCounter = waitTime;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                collision.transform.SetParent(transform);
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                collision.transform.SetParent(null);
            }
        }
    }
}
