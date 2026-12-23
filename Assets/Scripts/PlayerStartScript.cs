using UnityEngine;
using System.Collections;

public class PlayerStartScript : MonoBehaviour {
    
    public float RespawnTime;
    float DiedTime = -1f;
    public GameObject playerPrefab;

    void Awake()
    {
        Player.count = 0;
        LaserScript.count = 0;
    }

    void Start()
    {
        DiedTime = -1f;
    }

    void FixedUpdate()
    {
        if (Player.count == 0 && DiedTime < 0f)
        {
            DiedTime = Time.fixedTime;
        }

        if (DiedTime >= 0f && Time.fixedTime >= DiedTime + RespawnTime)
        {
            Instantiate(playerPrefab, transform.position, Quaternion.Euler(-90, 0, 0));
            DiedTime = -1f;
        }
    }
}
