using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace ProjectBlood
{
    public partial class EnemyFactory : ViewController
    {
        public static EnemyFactory Instance;
        public List<GameObject> enemyList = new();
        [SerializeField, Range(0, 100), Tooltip("3 分敌人中缝针的占比（%）")]
        private int stitcherWeight = 50;
        private GameObject stitcherPrefab;
        void Awake()
        {
            Instance = this;
            stitcherPrefab = Resources.Load<GameObject>("Enemies/Stitcher");
            if (stitcherPrefab == null)
                Debug.LogError("EnemyFactory could not load Resources/Enemies/Stitcher. Score 3 will use the configured enemy.", this);
        }

        void OnDestroy()
        {
            Instance = null;
        }

        public static GameObject EnemyByScore(int score)
        {
            if (score == 1) return Instantiate(Instance.enemyList[0]).Hide();
            if (score == 2) return Instantiate(Instance.enemyList[1]).Hide();
            if (score == 3)
            {
                var prefab = Instance.stitcherPrefab != null && Random.Range(0, 100) < Instance.stitcherWeight
                    ? Instance.stitcherPrefab
                    : Instance.enemyList[2];
                return Instantiate(prefab).Hide();
            }
            if (score == 4) return Instantiate(Instance.enemyList[3]).Hide();
            return null;
        }

    }
}
