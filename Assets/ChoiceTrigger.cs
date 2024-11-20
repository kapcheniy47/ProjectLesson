using UnityEngine;
using UnityEngine.SceneManagement;

public class ChoiceTrigger : MonoBehaviour
{
    [SerializeField] private GameObject _choiceGameObject;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _choiceGameObject.SetActive(true);
        }
    }
}
