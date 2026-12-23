using UnityEngine;
using System.Collections;

public class PlayerCircleStartScript : MonoBehaviour {

    public float RespawnTime;
    float DiedTime = -1f;
    public GameObject playerPrefab;

    void Awake()
    {
        PlayerCircleScript.count = 0;
        LaserScript.count = 0;
    }

    void Start()
    {
        DiedTime = -1f;
    }

    void FixedUpdate()
    {
        if (PlayerCircleScript.count == 0 && DiedTime < 0f)
        {
            DiedTime = Time.fixedTime;
        }

        if (DiedTime >= 0f && Time.fixedTime >= DiedTime + RespawnTime)
        {
            Instantiate(playerPrefab, transform.position, Quaternion.Euler(-90, 0, 180));
            DiedTime = -1f;
        }
    }
}
