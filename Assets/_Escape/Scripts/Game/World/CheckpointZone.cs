using System;
using DG.Tweening;
using Escape.Validation;
using UnityEngine;

namespace Escape.World
{
    /// <summary>
    /// Checkpoint pad with a hidden mailbox flag that springs up on activation.
    /// </summary>
    public class CheckpointZone : MonoBehaviour
    {
        [Tooltip("Unique checkpoint ID reported to run state.")]
        [SerializeField] private string _checkpointId = "cp_1";

        [Tooltip("Monotonic progression order; higher checkpoints supersede earlier ones.")]
        [Min(1)]
        [SerializeField] private int _order = 1;

        [Tooltip("Display name shown on the HUD toast when activated.")]
        [SerializeField] private string _displayName = "Checkpoint";

        [Tooltip("Respawn position and facing transform for this checkpoint.")]
        [RequiredField]
        [SerializeField] private Transform _spawnPoint;

        [Tooltip("Floor tile renderer switched between dormant and glowing respawn materials.")]
        [RequiredField]
        [SerializeField] private Renderer _padRenderer;

        [Tooltip("Optional glowing perimeter frame shown only while this is the active respawn point.")]
        [SerializeField] private GameObject _glowOverlay;

        [Tooltip("Optional point light enabled only while this is the active respawn point.")]
        [SerializeField] private Light _beaconLight;

        [Tooltip("Subtle dormant tile material applied before activation or when superseded.")]
        [RequiredField]
        [SerializeField] private Material _inactiveMaterial;

        [Tooltip("Glowing tile material applied while this checkpoint is the active respawn point.")]
        [RequiredField]
        [SerializeField] private Material _activeMaterial;

        [Tooltip("Beacon light color while this checkpoint is the active respawn point.")]
        [SerializeField] private Color _activeLightColor = new Color(0.22f, 0.95f, 0.45f, 1f);

        [Header("Flag Animation")]
        [Tooltip("Root pivot of the flag model; authored in its raised pose and retracted at startup.")]
        [RequiredField]
        [SerializeField] private Transform _flagPivot;

        [Tooltip("Local position offset applied when the flag is lowered and hidden into the floor.")]
        [SerializeField] private Vector3 _retractedFlagOffset = new Vector3(0f, -1.8f, 0f);

        [Tooltip("Local Euler angle offset applied when the flag is lowered (mailbox signal down angle).")]
        [SerializeField] private Vector3 _retractedFlagEulerOffset = new Vector3(0f, 0f, -72f);

        [Tooltip("Duration of the mailbox-style spring-up animation in seconds.")]
        [Min(0.05f)]
        [SerializeField] private float _flagRaiseDuration = 0.48f;

        private Vector3 _raisedFlagLocalPos;
        private Vector3 _raisedFlagLocalEuler;
        private bool _capturedInitialPose;
        private Sequence _raiseSeq;

        public event Action<CheckpointZone> Reached;

        public string Id => _checkpointId;
        public int Order => _order;
        public string DisplayName => _displayName;
        public Vector3 SpawnPosition => _spawnPoint != null ? _spawnPoint.position : transform.position;
        public Quaternion SpawnRotation => _spawnPoint != null ? _spawnPoint.rotation : transform.rotation;
        public bool IsActivated { get; private set; }
        public bool IsCurrentRespawn { get; private set; }

        private void Awake()
        {
            RequiredRef.Validate(this);
            CaptureInitialPose();
            ResetVisual();
        }

        private void OnDisable()
        {
            KillRaiseSequence();
        }

        public void SetActivated(bool active, bool animate)
        {
            if (!active)
            {
                ResetVisual();
                return;
            }

            CaptureInitialPose();
            IsActivated = true;
            SetCurrentRespawn(true);

            if (_flagPivot == null)
            {
                return;
            }

            KillRaiseSequence();
            _flagPivot.gameObject.SetActive(true);

            if (animate)
            {
                _flagPivot.localPosition = _raisedFlagLocalPos + _retractedFlagOffset;
                _flagPivot.localEulerAngles = _raisedFlagLocalEuler + _retractedFlagEulerOffset;

                Sequence seq = DOTween.Sequence();
                seq.Append(_flagPivot.DOLocalMove(_raisedFlagLocalPos, _flagRaiseDuration).SetEase(Ease.OutBack, 1.8f));
                seq.Join(_flagPivot.DOLocalRotate(_raisedFlagLocalEuler, _flagRaiseDuration, RotateMode.Fast).SetEase(Ease.OutBack, 2.0f));
                _raiseSeq = seq;
            }
            else
            {
                _flagPivot.localPosition = _raisedFlagLocalPos;
                _flagPivot.localEulerAngles = _raisedFlagLocalEuler;
            }
        }

        public void SetCurrentRespawn(bool isCurrent)
        {
            IsCurrentRespawn = isCurrent;

            if (_padRenderer != null)
            {
                Material mat = isCurrent ? _activeMaterial : _inactiveMaterial;
                if (mat != null)
                {
                    _padRenderer.sharedMaterial = mat;
                }
            }

            if (_glowOverlay != null)
            {
                _glowOverlay.SetActive(isCurrent);
            }

            if (_beaconLight != null)
            {
                _beaconLight.enabled = isCurrent;
                _beaconLight.color = _activeLightColor;
            }
        }

        public void ResetVisual()
        {
            CaptureInitialPose();
            KillRaiseSequence();
            IsActivated = false;
            SetCurrentRespawn(false);

            if (_flagPivot != null)
            {
                _flagPivot.localPosition = _raisedFlagLocalPos + _retractedFlagOffset;
                _flagPivot.localEulerAngles = _raisedFlagLocalEuler + _retractedFlagEulerOffset;
                _flagPivot.gameObject.SetActive(false);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (PlayerColliderUtility.IsPlayer(other) && Reached != null)
            {
                Reached.Invoke(this);
            }
        }

        private void CaptureInitialPose()
        {
            if (_capturedInitialPose || _flagPivot == null)
            {
                return;
            }

            _raisedFlagLocalPos = _flagPivot.localPosition;
            _raisedFlagLocalEuler = _flagPivot.localEulerAngles;
            _capturedInitialPose = true;
        }

        private void KillRaiseSequence()
        {
            TweenUtility.Kill(ref _raiseSeq);
        }
    }
}
