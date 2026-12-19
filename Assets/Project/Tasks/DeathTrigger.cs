using UnityEngine;

public class DeathTrigger : MonoBehaviour
{
    [SerializeField] private AudioClip _soundTrigger;
    [SerializeField] private AudioSource _soundSource;
    [SerializeField] private GameObject _panelWinOrLose;
    [SerializeField] private Camera _cameraPlayer;
    [SerializeField] private PlayerMoveController _playerMoveController;
    [SerializeField] private LayerMask _lightLayerMask;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        _soundSource.PlayOneShot(_soundTrigger);
        _panelWinOrLose.SetActive(true);

        // Свет не просвечивает через интерфейс
        if (_cameraPlayer != null)
            _cameraPlayer.cullingMask &= ~_lightLayerMask.value;

        _playerMoveController.enabled = false;
    }
}