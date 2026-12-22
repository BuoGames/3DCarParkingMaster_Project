using System;
using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>Sahnedeki tek bir yerleştirilmiş parçanın verisi.</summary>
    [Serializable]
    public class LevelItemData
    {
        public string id;          // PrefabCatalog'daki parça kimliği
        public Vector3 position;
        public Vector3 euler;      // rotasyon (Euler açıları)
        public Vector3 scale = Vector3.one;
        public string category;     // Vehicle / Road / Environment ... (LevelTag > Layer > Klasör)
    }

    /// <summary>Bir trafik rotasının verisi (waypoint listesi + araç id).</summary>
    [Serializable]
    public class TrafficRouteData
    {
        public string carId;                // PrefabCatalog'daki araç id'si
        public List<Vector3> waypoints = new List<Vector3>();
    }

    /// <summary>Bir roam alanının verisi (merkez + boyut + araç listesi).</summary>
    [Serializable]
    public class RoamAreaData
    {
        public Vector3 center;
        public Vector3 size = new Vector3(20f, 0f, 20f); // x = genişlik, z = derinlik
        public List<string> carIds = new List<string>();  // Bu alanda dolaşacak araçlar
    }

    public enum DailyChallengeType { CompleteLevel, NoCollisions, FinishUnderTime }

    public enum ParkingTaskType { AnyDirection, ForwardOnly, ReverseOnly, Precision, NoCollision }

    [Serializable]
    public class DailyChallengeData
    {
        public DailyChallengeType type = DailyChallengeType.CompleteLevel;
        public float targetSeconds = 60f;
        public int medalReward = 1;
    }

    /// <summary>Bir seviyenin tüm verisi. JSON'a bu serialize edilir.</summary>
    [Serializable]
    public class LevelData
    {
        public string levelName = "Level 1";
        public int levelNumber = 1;
        public string description = "";

        public int width = 20;
        public int height = 14;
        public float gridSize = 1f;

        public bool timeLimitOn = false;
        public float timeLimit = 150f;      // saniye
        public int movingVehicles = 0;
        public string trafficSpeed = "Normal";

        public bool hasStart = false;
        public Vector3 startPos;
        public float startRot;
        public Vector3 startSize;   // (0 ise varsayılan kullanılır)
        public bool hasFinish = false;
        public Vector3 finishPos;
        public float finishRot;
        public Vector3 finishSize;
        public bool showParkingTask;
        public ParkingTaskType parkingTask = ParkingTaskType.AnyDirection;

        [Header("Fuel")]
        public bool fuelEnabled = true;
        [Min(0.1f)] public float fuelDurationMinutes = 4f;
        [Range(10f, 15f)] public float refuelDurationSeconds = 12f;
        [Min(0f)] public float fuelWarningSeconds = 30f;
        public Vector3 fuelStationPosition;
        [Min(1f)] public float fuelStationRadius = 4f;

        [Header("Medal targets")]
        public float threeStarMaxTime = 25f;
        public float twoStarMaxTime = 50f;
        public int threeStarMaxCollisions = 0;
        public int twoStarMaxCollisions = 2;

        public List<DailyChallengeData> dailyChallenges = new List<DailyChallengeData>();

        public List<LevelItemData> items = new List<LevelItemData>();
        public List<TrafficRouteData> trafficRoutes = new List<TrafficRouteData>();
        public List<RoamAreaData> roamAreas = new List<RoamAreaData>();
    }
}
