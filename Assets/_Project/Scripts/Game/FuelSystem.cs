using UnityEngine;

namespace AracPark
{
    /// <summary>Level yakıt sayacı ve istasyonda bekleyerek yakıt doldurma.</summary>
    public sealed class FuelSystem : MonoBehaviour
    {
        const float EmptyFuelDriveMultiplier = 0.25f;
        const float EmptyFuelFailDelaySeconds = 15f;
        LevelData _data;
        GameObject _car;
        Transform _levelRoot;
        float _remaining;
        float _refuelRemaining;
        float _fullMessageUntil;
        float _emptyFuelFailRemaining;
        bool _enabledForLevel;
        bool _stationAvailable;
        bool _emptyFuelFailCountdownStarted;
        Vector3 _stationPosition;
        bool _lowFuelSoundPlayed;
        bool _emptyFuelSoundPlayed;

        public void Configure(LevelData data, GameObject playerCar, Transform levelRoot)
        {
            _data = data;
            _car = playerCar;
            _levelRoot = levelRoot;
            _enabledForLevel = data != null && data.fuelEnabled && playerCar != null;
            _stationAvailable = false;
            if (_enabledForLevel && levelRoot != null)
            {
                foreach (Transform child in levelRoot)
                {
                    var tag = child.GetComponent<LevelTag>();
                    if (tag == null || tag.category != LevelTag.Category.Station) continue;
                    _stationPosition = child.position;
                    _stationAvailable = true;
                    break;
                }
                if (!_stationAvailable) Debug.LogWarning("FuelSystem: No level object has LevelTag category Station. Add and tag your gas station prefab in the Level Editor.");
            }
            _remaining = _enabledForLevel ? Mathf.Max(0.1f, data.fuelDurationMinutes) * 60f : 0f;
            _refuelRemaining = 0f;
            _fullMessageUntil = 0f;
            _emptyFuelFailRemaining = 0f;
            _emptyFuelFailCountdownStarted = false;
            _lowFuelSoundPlayed = false;
            _emptyFuelSoundPlayed = false;
            var controller = _car != null ? _car.GetComponent<CarController>() : null;
            if (controller != null) controller.SetFuelPowerMultiplier(1f);
            if (GameHud.Instance != null) GameHud.Instance.SetFuelStatus(_enabledForLevel, _remaining, data != null ? data.fuelWarningSeconds : 30f, false, 0f, false);
        }

        /// <summary>Fills fuel after a rewarded video completes.</summary>
        public void FillForRewardedAd()
        {
            if (!_enabledForLevel || _data == null || _car == null) return;
            _remaining = Mathf.Max(0.1f, _data.fuelDurationMinutes) * 60f;
            _refuelRemaining = 0f;
            _fullMessageUntil = Time.time + 2f;
            _emptyFuelFailRemaining = 0f;
            _emptyFuelFailCountdownStarted = false;
            _lowFuelSoundPlayed = false;
            _emptyFuelSoundPlayed = false;
            var controller = _car.GetComponent<CarController>();
            if (controller != null) controller.SetFuelPowerMultiplier(1f);
            // Reklamla doldurmada istasyon pompa sesi CALMAZ; varsa suren dongu de susar.
            if (GameAudio.Instance != null) GameAudio.Instance.SetRefuelLoop(false);
            if (GameHud.Instance != null) GameHud.Instance.SetFuelStatus(true, _remaining, _data.fuelWarningSeconds, false, 0f, true);
        }

        void OnDisable()
        {
            if (GameAudio.Instance != null) GameAudio.Instance.SetRefuelLoop(false);
        }

        void Update()
        {
            if (!_enabledForLevel || _data == null || _car == null) return;
            bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            if (!playing)
            {
                if (GameAudio.Instance != null) GameAudio.Instance.SetRefuelLoop(false);
                return;
            }

            if (_remaining > 0f) _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
            if (!_lowFuelSoundPlayed && _remaining > 0f && _remaining <= _data.fuelWarningSeconds)
            {
                _lowFuelSoundPlayed = true;
                if (GameAudio.Instance != null) GameAudio.Instance.PlayFuelWarning(false);
            }
            if (!_emptyFuelSoundPlayed && _remaining <= 0f)
            {
                _emptyFuelSoundPlayed = true;
                _emptyFuelFailRemaining = EmptyFuelFailDelaySeconds;
                _emptyFuelFailCountdownStarted = true;
                if (GameAudio.Instance != null) GameAudio.Instance.PlayFuelWarning(true);
            }
            var controller = _car.GetComponent<CarController>();
            bool empty = _remaining <= 0f;
            if (controller != null) controller.SetFuelPowerMultiplier(empty ? EmptyFuelDriveMultiplier : 1f);

            bool inside = Vector2.Distance(new Vector2(_car.transform.position.x, _car.transform.position.z),
                new Vector2(_stationPosition.x, _stationPosition.z)) <= Mathf.Max(1f, _data.fuelStationRadius);
            var rb = _car.GetComponent<Rigidbody>();
            bool stopped = rb == null || new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude < 0.35f;
            bool refueling = empty && _stationAvailable && inside && stopped;
            if (empty && _emptyFuelFailCountdownStarted && !refueling)
            {
                _emptyFuelFailRemaining = Mathf.Max(0f, _emptyFuelFailRemaining - Time.deltaTime);
                if (_emptyFuelFailRemaining <= 0f && GameManager.Instance != null)
                {
                    GameManager.Instance.Fail(FailReason.OutOfFuel);
                    return;
                }
            }

            if (refueling)
            {
                _refuelRemaining = Mathf.Max(0f, _refuelRemaining <= 0f ? Mathf.Clamp(_data.refuelDurationSeconds, 10f, 15f) : _refuelRemaining - Time.deltaTime);
                if (_refuelRemaining <= 0.001f)
                {
                    _remaining = Mathf.Max(0.1f, _data.fuelDurationMinutes) * 60f;
                    _refuelRemaining = 0f;
                    _fullMessageUntil = Time.time + 2f;
                    empty = false;
                    _lowFuelSoundPlayed = false;
                    _emptyFuelSoundPlayed = false;
                    _emptyFuelFailRemaining = 0f;
                    _emptyFuelFailCountdownStarted = false;
                    if (controller != null) controller.SetFuelPowerMultiplier(1f);
                }
            }
            else if (_refuelRemaining > 0f) _refuelRemaining = 0f;

            // Pompa sesi SADECE istasyonda, doldurma devam ettigi surece calar.
            // Dolum bitince (_refuelRemaining = 0) ya da oyuncu ayrilinca susar.
            if (GameAudio.Instance != null)
                GameAudio.Instance.SetRefuelLoop(refueling && _refuelRemaining > 0.001f);

            bool fullMessage = Time.time < _fullMessageUntil;
            if (GameHud.Instance != null)
                GameHud.Instance.SetFuelStatus(true, _remaining, _data.fuelWarningSeconds, refueling, _refuelRemaining, fullMessage);
        }

    }
}
