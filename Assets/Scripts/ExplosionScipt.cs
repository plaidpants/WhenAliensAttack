using UnityEngine;
using System.Collections;

public class ExplosionScipt : MonoBehaviour {

    void Start()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.velocity = Random.onUnitSphere * Random.Range(0.5f, 10f);
        rb.angularVelocity = Random.onUnitSphere * Random.Range(0.5f, 10f);
        transform.rotation = Random.rotation;
    }
}
