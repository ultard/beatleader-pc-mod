using BeatLeader.Utils;
using UnityEngine;
using VRUIControls;
using Zenject;

namespace BeatLeader.Replayer.Tweaking {
    internal class GarbageDisablerTweak : GameTweak {
        [Inject] private readonly MainCamera _mainCamera;

        [FirstResource(RequireActiveInHierarchy = true)] 
        private readonly SaberBurnMarkArea _burnMarkArea;
        
        [FirstResource] 
        private readonly VRLaserPointer _pointer;

        private AudioListener? _audioListener;
        private Transform? _audioListenerParent;

        public override void Initialize() {
            this.LoadResources();

            _pointer.gameObject.SetActive(!InputUtils.UsesFPFC);
            _burnMarkArea.gameObject.SetActive(!InputUtils.UsesFPFC);
            DetachAudioListener();
            _mainCamera.gameObject.SetActive(false);
        }

        // Since 1.46 the gameplay AudioListener lives on a child of the main camera,
        // so disabling the camera would leave the scene without an active listener (no sound)
        private void DetachAudioListener() {
            var listener = _mainCamera.GetComponentInChildren<AudioListener>(true);
            if (listener == null || listener.gameObject == _mainCamera.gameObject) return;
            _audioListener = listener;
            _audioListenerParent = listener.transform.parent;
            listener.transform.SetParent(_mainCamera.transform.parent, true);
        }

        private void RestoreAudioListener() {
            if (_audioListener == null || _audioListenerParent == null) return;
            _audioListener.transform.SetParent(_audioListenerParent, false);
            _audioListener = null;
        }
        public override void Dispose() {
            if (_pointer != null)
                _pointer.gameObject.SetActive(true);

            if (_burnMarkArea != null)
                _burnMarkArea.gameObject.SetActive(true);

            RestoreAudioListener();

            if (_mainCamera != null)
                _mainCamera.gameObject.SetActive(true);
        }
    }
}
