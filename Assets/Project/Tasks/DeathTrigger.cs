using UnityEngine;

public class DeathTrigger : MonoBehaviour
{
    [SerializeField] private AudioClip _soundTrigger;
    [SerializeField] private AudioSource _soundSource;
    [SerializeField] private GameObject _panelWinOrLose;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _soundSource.PlayOneShot(_soundTrigger);
            _panelWinOrLose.SetActive(true);
        }
    }
}
